<script setup>
import { computed, onActivated, reactive, ref } from 'vue'
import { api, CATEGORIES, formatMoney } from '../api.js'
import NameSelect from '../components/NameSelect.vue'

const budgets = ref([])
const expectedNames = ref({})
// Suggested monthly costs from past spending (GET api/Budgets/Suggested, default window).
const suggestions = ref([])
const blankForm = () => ({ id: null, category: 'Bill', name: '', amount: '', autoApply: false, day: 1, start: '' })
const form = reactive(blankForm())
const reset = () => Object.assign(form, blankForm())

async function loadSuggestions() {
  try {
    suggestions.value = await api('GET', 'Budgets/Suggested')
  } catch {
    suggestions.value = [] // Shown in the error ribbon; the budgets still load.
  }
}

async function load() {
  const [b, names] = await Promise.all([api('GET', 'Budgets'), api('GET', 'Utilities/ExpectedNames'), loadSuggestions()])
  budgets.value = b
  expectedNames.value = names
}

const keyOf = (category, name) => `${category}\u0000${name}`
const suggestionByKey = computed(() => new Map(suggestions.value.map(s => [keyOf(s.category, s.name), s.amount])))
const suggestedFor = b => suggestionByKey.value.get(keyOf(b.category, b.name))

const groups = computed(() => CATEGORIES.map(category => {
  const items = budgets.value
    .filter(b => b.category === category)
    .sort((a, b) => a.name.localeCompare(b.name))
  const suggestedTotal = suggestions.value.filter(s => s.category === category).reduce((sum, s) => sum + s.amount, 0)
  return { category, items, total: items.reduce((sum, b) => sum + b.amount, 0), suggestedTotal }
}))
const grandTotal = computed(() => budgets.value.reduce((sum, b) => sum + b.amount, 0))
const suggestedGrandTotal = computed(() => suggestions.value.reduce((sum, s) => sum + s.amount, 0))

// Suggestions with no budget of the same category and name.
const unbudgeted = computed(() => {
  const budgeted = new Set(budgets.value.map(b => keyOf(b.category, b.name)))
  return suggestions.value
    .filter(s => !budgeted.has(keyOf(s.category, s.name)))
    .sort((a, b) => CATEGORIES.indexOf(a.category) - CATEGORIES.indexOf(b.category) || a.name.localeCompare(b.name))
})

const formEl = ref(null)
const showForm = () => formEl.value?.scrollIntoView({ behavior: 'smooth', block: 'start' })

// Fills the add form from a suggestion; nothing is saved until the user clicks Add.
function useSuggestion(s) {
  reset()
  Object.assign(form, { category: s.category, name: s.name, amount: s.amount })
  showForm()
}

// Opens a budget in the edit form with the suggested amount; nothing is saved until the user clicks Save.
function editWithSuggestion(b) {
  edit(b)
  form.amount = suggestedFor(b)
  showForm()
}

async function save() {
  const autoApply = form.category === 'Subscription' && form.autoApply
  const body = {
    category: form.category,
    name: form.name.trim(),
    amount: Number(form.amount),
    automaticApplicationDay: autoApply ? Number(form.day) : null,
    automaticApplicationStart: autoApply && form.start ? form.start : null
  }
  if (form.id) await api('PUT', 'Budgets', { body: { ...body, id: form.id } })
  else await api('POST', 'Budgets', { body })
  reset()
  await load()
}

function edit(b) {
  Object.assign(form, {
    id: b.id,
    category: b.category,
    name: b.name,
    amount: b.amount,
    autoApply: b.automaticApplicationDay != null,
    day: b.automaticApplicationDay ?? 1,
    start: b.automaticApplicationStart ?? ''
  })
}

async function remove(b) {
  if (!confirm(`Delete the budget for "${b.name}"?`)) return
  await api('DELETE', `Budgets/${b.id}`)
  if (form.id === b.id) reset()
  await load()
}

onActivated(load)
</script>

<template>
  <section>
    <h2>Manage Budgets</h2>

    <form ref="formEl" class="card form-grid" @submit.prevent="save">
      <h3>{{ form.id ? 'Edit expected cost' : 'Add expected cost' }}</h3>
      <label>Category
        <select v-model="form.category">
          <option v-for="c in CATEGORIES" :key="c" :value="c">{{ c }}</option>
        </select>
      </label>
      <label>Name <NameSelect v-model="form.name" :options="expectedNames[form.category] ?? []" required /></label>
      <label>Expected monthly cost <input v-model="form.amount" type="number" min="0.01" step="0.01" required /></label>
      <template v-if="form.category === 'Subscription'">
        <label class="checkbox"><input v-model="form.autoApply" type="checkbox" /> Auto-apply each month</label>
        <template v-if="form.autoApply">
          <label>Day of month <input v-model="form.day" type="number" min="1" max="31" required /></label>
          <label>Start date (optional) <input v-model="form.start" type="date" /></label>
        </template>
      </template>
      <div class="actions">
        <button type="submit">{{ form.id ? 'Save' : 'Add' }}</button>
        <button v-if="form.id" type="button" @click="reset">Cancel</button>
      </div>
    </form>

    <p class="total">
      Total expected per month: <strong>{{ formatMoney(grandTotal) }}</strong>
      <span v-if="suggestions.length" class="muted"> (suggested {{ formatMoney(suggestedGrandTotal) }})</span>
    </p>
    <p class="muted">Suggested amounts are worked out from your recorded spending, up to the end of last month.</p>

    <div v-for="g in groups" :key="g.category" class="group">
      <h3>
        {{ g.category }} <span class="muted">— {{ formatMoney(g.total) }} / month<template v-if="suggestions.length">, suggested {{ formatMoney(g.suggestedTotal) }}</template></span>
      </h3>
      <p v-if="!g.items.length" class="muted">None yet.</p>
      <table v-else>
        <thead>
          <tr><th>Name</th><th>Expected / month</th><th>Suggested / month</th><th v-if="g.category === 'Subscription'">Auto-apply</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="b in g.items" :key="b.id">
            <td>{{ b.name }}</td>
            <td class="num">{{ formatMoney(b.amount) }}</td>
            <td class="num">
              <template v-if="suggestedFor(b) != null">{{ formatMoney(suggestedFor(b)) }}</template>
              <span v-else class="muted">—</span>
            </td>
            <td v-if="g.category === 'Subscription'">
              <span v-if="b.automaticApplicationDay">
                Day {{ b.automaticApplicationDay }}<span v-if="b.automaticApplicationStart">, from {{ b.automaticApplicationStart }}</span>
              </span>
              <span v-else class="muted">off</span>
            </td>
            <td class="row-actions">
              <button @click="edit(b)">Edit</button>
              <button v-if="suggestedFor(b) != null && suggestedFor(b) !== b.amount" title="Open in the edit form with the suggested amount" @click="editWithSuggestion(b)">Use suggested</button>
              <button class="danger" @click="remove(b)">Delete</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <div v-if="unbudgeted.length" class="group">
      <h3>Suggested, not yet budgeted</h3>
      <table>
        <thead>
          <tr><th>Category</th><th>Name</th><th>Suggested / month</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="s in unbudgeted" :key="keyOf(s.category, s.name)">
            <td>{{ s.category }}</td>
            <td>{{ s.name }}</td>
            <td class="num">{{ formatMoney(s.amount) }}</td>
            <td class="row-actions">
              <button title="Fill the add form with this suggestion" @click="useSuggestion(s)">Add as budget</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>
