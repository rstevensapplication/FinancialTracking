<script setup>
import { computed, onMounted, ref } from 'vue'
import { Line } from 'vue-chartjs'
import { Chart, registerables } from 'chart.js'
import { api, addMonths, firstOfMonth, formatMoney, isoMonth, lastOfMonth } from '../api.js'

Chart.register(...registerables)

const COLORS = { Subscription: '#2a78c4', Bill: '#c46a2a', Emergency: '#b8324a', Resource: '#2e9a5a' }

const thisMonth = isoMonth(new Date())
const projectionMonth = ref(thisMonth)
const startMonth = ref(addMonths(thisMonth, -12))
const endMonth = ref(addMonths(thisMonth, 12))
const history = ref([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    history.value = await api('GET', 'History', {
      query: {
        projectionDate: projectionMonth.value ? firstOfMonth(projectionMonth.value) : null,
        start: startMonth.value ? firstOfMonth(startMonth.value) : null,
        end: endMonth.value ? lastOfMonth(endMonth.value) : null
      }
    })
  } catch {
    // Shown in the error ribbon.
  } finally {
    loading.value = false
  }
}

const monthOf = date => date.slice(0, 7)

function labelsFor(categories) {
  const months = new Set()
  for (const c of categories) for (const p of [...c.projected, ...c.actual]) months.add(monthOf(p.date))
  return [...months].sort()
}

function seriesFor(points, labels) {
  const byMonth = Object.fromEntries(points.map(p => [monthOf(p.date), p.amount]))
  return labels.map(m => byMonth[m] ?? null)
}

function chartData(categories) {
  const labels = labelsFor(categories)
  const datasets = []
  for (const c of categories) {
    const color = COLORS[c.category] ?? '#666'
    datasets.push({ label: `${c.category} (expected)`, data: seriesFor(c.projected, labels), borderColor: color, backgroundColor: color, borderDash: [6, 4], pointRadius: 0 })
    datasets.push({ label: `${c.category} (actual)`, data: seriesFor(c.actual, labels), borderColor: color, backgroundColor: color })
  }
  return { labels, datasets }
}

const expenseCategories = computed(() => history.value.filter(c => c.category !== 'Resource'))
const resourceCategories = computed(() => history.value.filter(c => c.category === 'Resource'))
const expenseChart = computed(() => chartData(expenseCategories.value))
const resourceChart = computed(() => chartData(resourceCategories.value))

// Actual spending per name, one table per category.
const nameTables = computed(() => expenseCategories.value.map(c => {
  const months = labelsFor([{ projected: [], actual: c.actualByName.flatMap(n => n.actual) }])
  return {
    category: c.category,
    months,
    rows: c.actualByName.map(n => ({ name: n.name, values: seriesFor(n.actual, months) }))
  }
}))

const chartOptions = {
  responsive: true,
  maintainAspectRatio: false,
  interaction: { mode: 'index', intersect: false },
  scales: { y: { ticks: { callback: v => formatMoney(v) } } },
  plugins: { tooltip: { callbacks: { label: ctx => `${ctx.dataset.label}: ${formatMoney(ctx.parsed.y)}` } } }
}

onMounted(load)
</script>

<template>
  <section>
    <h2>Dashboard</h2>
    <form class="toolbar" @submit.prevent="load">
      <label>From <input v-model="startMonth" type="month" /></label>
      <label>Project from <input v-model="projectionMonth" type="month" /></label>
      <label>To <input v-model="endMonth" type="month" /></label>
      <button type="submit" :disabled="loading">Update</button>
    </form>
    <p class="muted">Dashed lines are expected values; solid lines are actual. Before the projection month, expected equals actual.</p>

    <h3>Expenses by category (monthly)</h3>
    <div class="chart"><Line :data="expenseChart" :options="chartOptions" /></div>

    <h3>Resources: projected balance</h3>
    <p v-if="!resourceCategories.length || !resourceCategories[0].actual.length" class="muted">No resource check-ins in this range yet.</p>
    <div class="chart"><Line :data="resourceChart" :options="chartOptions" /></div>

    <h3>Actual spending by name</h3>
    <details v-for="table in nameTables" :key="table.category">
      <summary>{{ table.category }}</summary>
      <p v-if="!table.rows.length" class="muted">No expenses recorded.</p>
      <div v-else class="scroll-x">
        <table>
          <thead>
            <tr><th>Name</th><th v-for="m in table.months" :key="m">{{ m }}</th></tr>
          </thead>
          <tbody>
            <tr v-for="row in table.rows" :key="row.name">
              <td>{{ row.name }}</td>
              <td v-for="(v, i) in row.values" :key="i" class="num">{{ formatMoney(v) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </details>
  </section>
</template>
