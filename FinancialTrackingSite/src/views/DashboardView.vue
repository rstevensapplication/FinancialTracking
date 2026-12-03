<script setup>
import { computed, onActivated, reactive, ref, watch } from 'vue'
import { Line } from 'vue-chartjs'
import { Chart, registerables } from 'chart.js'
import { api, addMonths, firstOfMonth, formatMoney, formatWholeDollars, isoMonth, lastOfMonth } from '../api.js'

Chart.register(...registerables)

const COLORS = { Subscription: '#2a78c4', Bill: '#c46a2a', Emergency: '#b8324a', Resource: '#2e9a5a' }
// Name lines just cycle through these; a name breakdown is usually viewed one category at a time.
const NAME_COLORS = ['#7a4fb5', '#1b9e9e', '#d4a017', '#e0609a', '#5b8c2a', '#8c5a2b', '#4f6fd1', '#c43c2a', '#6b7a8f']

function loadSaved(key) {
  try {
    const saved = JSON.parse(localStorage.getItem(key))
    if (saved && typeof saved === 'object') return saved
  } catch { /* Unreadable: fall back to the defaults. */ }
  return null
}

// The range inputs and the line options are saved in localStorage, so they survive leaving the view,
// logging out and closing the browser. Each has its own reset button.
const RANGE_KEY = 'dashboard.range'
const LINES_KEY = 'dashboard.lines'

// --- Range ---
const thisMonth = isoMonth(new Date())
const defaultRange = () => ({ projection: thisMonth, start: addMonths(thisMonth, -12), end: addMonths(thisMonth, 12) })

// The API refuses a projection month after the current month.
const clampProjection = month => (month && month > thisMonth ? thisMonth : month)

const initial = { ...defaultRange(), ...loadSaved(RANGE_KEY) }
initial.projection = clampProjection(initial.projection)
const projectionMonth = ref(initial.projection)
const startMonth = ref(initial.start)
const endMonth = ref(initial.end)

watch([projectionMonth, startMonth, endMonth], ([projection, start, end]) =>
  localStorage.setItem(RANGE_KEY, JSON.stringify({ projection, start, end })))

function resetRange() {
  const d = defaultRange()
  projectionMonth.value = d.projection
  startMonth.value = d.start
  endMonth.value = d.end
  localStorage.removeItem(RANGE_KEY)
  load()
}

// --- Line options: { [category]: { show, right, names: { [name]: { show, right } } } } ---
// A category's "show" draws both its expected and actual lines.
// Defaults: every category, no names; Resources on the right axis.
const defaultCategory = category => ({ show: true, right: category === 'Resource', names: {} })
const defaultName = category => ({ show: false, right: category === 'Resource' })

const lineOptions = reactive(loadSaved(LINES_KEY) ?? {})
watch(lineOptions, value => localStorage.setItem(LINES_KEY, JSON.stringify(value)), { deep: true })

// Adds defaults for any category or name not seen before, so the template can bind to them.
function ensureLineOptions(categories) {
  for (const c of categories) {
    const opts = (lineOptions[c.category] ??= defaultCategory(c.category))
    // Options saved before the single checkbox had separate expected/actual flags.
    if (opts.show === undefined) opts.show = !!(opts.expected || opts.actual)
    delete opts.expected
    delete opts.actual
    opts.names ??= {}
    for (const n of c.actualByName) opts.names[n.name] ??= defaultName(c.category)
  }
}

function resetLineOptions() {
  for (const key of Object.keys(lineOptions)) delete lineOptions[key]
  ensureLineOptions(history.value)
}

// --- Data ---
const history = ref([])
const loadedProjection = ref('')
const loading = ref(false)

async function load() {
  projectionMonth.value = clampProjection(projectionMonth.value)
  loading.value = true
  try {
    const result = await api('GET', 'History', {
      query: {
        projectionDate: projectionMonth.value ? firstOfMonth(projectionMonth.value) : null,
        start: startMonth.value ? firstOfMonth(startMonth.value) : null,
        end: endMonth.value ? lastOfMonth(endMonth.value) : null
      }
    })
    ensureLineOptions(result)
    loadedProjection.value = projectionMonth.value
    history.value = result
  } catch {
    // Shown in the error ribbon.
  } finally {
    loading.value = false
  }
}

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const monthOf = date => date.slice(0, 7)
const formatMonth = month => `${MONTH_NAMES[Number(month.slice(5, 7)) - 1]} '${month.slice(2, 4)}`

// A month with no point, or a point whose amount is null, becomes null: Chart.js draws no point there and
// breaks the line (spanGaps is off), and the tooltip leaves it out.
function seriesFor(points, labels) {
  const byMonth = Object.fromEntries(points.map(p => [monthOf(p.date), p.amount ?? null]))
  return labels.map(m => byMonth[m] ?? null)
}

// Every possible line, whether shown or not: { label, category, axis, dataset }.
const lines = computed(() => {
  const months = new Set()
  for (const c of history.value) {
    for (const p of [...c.projected, ...c.actual, ...c.actualByName.flatMap(n => n.actual)]) months.add(monthOf(p.date))
  }
  const labels = [...months].sort()

  const result = []
  let nameIndex = 0
  for (const c of history.value) {
    const opts = lineOptions[c.category]
    if (!opts) continue
    const color = COLORS[c.category] ?? '#666'
    const axis = opts.right ? 'y2' : 'y'
    if (opts.show) {
      // Both lines share the category's colour; `expected` marks the dashed one for the tooltip filter.
      result.push({ category: c.category, axis, dataset: { label: c.category, data: seriesFor(c.actual, labels), borderColor: color, backgroundColor: color, yAxisID: axis } })
      result.push({ category: c.category, axis, dataset: { label: `${c.category} (expected)`, expected: true, data: seriesFor(c.projected, labels), borderColor: color, backgroundColor: color, borderDash: [6, 4], pointRadius: 0, yAxisID: axis } })
    }
    for (const n of c.actualByName) {
      const nameOpts = opts.names?.[n.name]
      const nameColor = NAME_COLORS[nameIndex++ % NAME_COLORS.length]
      if (!nameOpts?.show) continue
      const nameAxis = nameOpts.right ? 'y2' : 'y'
      result.push({ category: c.category, axis: nameAxis, dataset: { label: `${c.category}: ${n.name}`, data: seriesFor(n.actual, labels), borderColor: nameColor, backgroundColor: nameColor, borderWidth: 1.5, pointRadius: 2, yAxisID: nameAxis } })
    }
  }
  return { labels, result }
})

const chartData = computed(() => ({ labels: lines.value.labels, datasets: lines.value.result.map(l => l.dataset) }))

// The categories with a line on an axis; an axis with none is hidden.
function axisCategories(axis) {
  return [...new Set(lines.value.result.filter(l => l.axis === axis).map(l => l.category))]
}

function yAxis(axis, position) {
  const categories = axisCategories(axis)
  return {
    display: categories.length > 0,
    position,
    title: { display: true, text: categories.join(', ') },
    ticks: { callback: v => formatWholeDollars(v) },
    grid: { drawOnChartArea: axis === 'y' || !axisCategories('y').length }
  }
}

const chartOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  interaction: { mode: 'index', intersect: false },
  scales: {
    x: { ticks: { maxRotation: 0, callback(value) { return formatMonth(this.getLabelForValue(value)) } } },
    y: yAxis('y', 'left'),
    y2: yAxis('y2', 'right')
  },
  plugins: {
    legend: { display: false },
    tooltip: {
      // Lists only the actual value, except in months with no actual (the future), where it shows the expected one.
      filter: (item, _, items, data) => {
        if (item.parsed.y === null || Number.isNaN(item.parsed.y)) return false
        if (!item.dataset.expected) return true
        const actualIndex = item.datasetIndex - 1 // the actual line is pushed just before its expected line
        return data.datasets[actualIndex]?.data[item.dataIndex] == null
      },
      callbacks: {
        title: items => (items.length ? formatMonth(items[0].label) : ''),
        label: ctx => `${ctx.dataset.label}: ${formatMoney(ctx.parsed.y)}`
      }
    }
  }
}))

// Draws a dashed vertical line at the projection month of the loaded data.
const projectionLinePlugin = {
  id: 'projectionLine',
  afterDatasetsDraw(chart) {
    const index = chart.data.labels.indexOf(loadedProjection.value)
    if (index < 0) return
    const x = chart.scales.x.getPixelForValue(index)
    const { top, bottom } = chart.chartArea
    const ctx = chart.ctx
    ctx.save()
    ctx.strokeStyle = '#8a94a3'
    ctx.setLineDash([4, 4])
    ctx.beginPath()
    ctx.moveTo(x, top)
    ctx.lineTo(x, bottom)
    ctx.stroke()
    ctx.setLineDash([])
    ctx.fillStyle = '#4a5563'
    ctx.font = '11px sans-serif'
    ctx.fillText('Projection', x + 4, top + 12)
    ctx.restore()
  }
}

onActivated(load)
</script>

<template>
  <section>
    <h2>Dashboard</h2>
    <form class="toolbar" @submit.prevent="load">
      <label>From <input v-model="startMonth" type="month" /></label>
      <label>Project from <input v-model="projectionMonth" type="month" :max="thisMonth" /></label>
      <label>To <input v-model="endMonth" type="month" /></label>
      <button type="submit" :disabled="loading">Update</button>
      <button type="button" :disabled="loading" @click="resetRange">Reset to default</button>
    </form>
    <p class="muted">Dashed lines are expected values; solid lines are actual. Before the projection month, expected equals actual.</p>

    <div class="chart"><Line :data="chartData" :options="chartOptions" :plugins="[projectionLinePlugin]" /></div>

    <div class="line-options">
      <div class="line-options-header">
        <h3>Lines</h3>
        <button type="button" @click="resetLineOptions">Restore default lines</button>
      </div>
      <div v-for="c in history" :key="c.category" class="line-category">
        <div class="line-row">
          <span class="swatch" :style="{ background: COLORS[c.category] ?? '#666' }"></span>
          <strong class="line-name">{{ c.category }}</strong>
          <label><input v-model="lineOptions[c.category].show" type="checkbox" /> Show</label>
          <label><input v-model="lineOptions[c.category].right" type="checkbox" /> Right axis</label>
        </div>
        <details v-if="c.actualByName.length">
          <summary>{{ c.category === 'Resource' ? 'Resources' : 'Names' }} ({{ c.actualByName.length }})</summary>
          <div v-for="n in c.actualByName" :key="n.name" class="line-row nested">
            <span class="line-name">{{ n.name }}</span>
            <label><input v-model="lineOptions[c.category].names[n.name].show" type="checkbox" /> Show</label>
            <label><input v-model="lineOptions[c.category].names[n.name].right" type="checkbox" /> Right axis</label>
          </div>
        </details>
      </div>
    </div>
  </section>
</template>

<style scoped>
.line-options { margin-top: 12px; }
.line-options-header { display: flex; align-items: center; gap: 12px; }
.line-options-header h3 { margin: 0; }
.line-category { margin-top: 8px; }
.line-row { display: flex; align-items: center; gap: 14px; padding: 2px 0; }
.line-row.nested { padding-left: 24px; }
.line-row label { display: flex; align-items: center; gap: 4px; }
.line-name { min-width: 140px; }
.swatch { width: 12px; height: 12px; border-radius: 2px; display: inline-block; }
details { margin: 2px 0 0 22px; }
</style>
