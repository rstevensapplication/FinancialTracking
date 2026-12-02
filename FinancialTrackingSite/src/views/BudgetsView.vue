<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { api, CATEGORIES, formatMoney } from '../api.js'

const budgets = ref([])
const expectedNames = ref({})
const blankForm = () => ({ id: null, category: 'Bill', name: '', amount: '', autoApply: false, day: 1, start: '' })
const form = reactive(blankForm())
const reset = () => Object.assign(form, blankForm())

async function load() {
  const [b, names] = await Promise.all([api('GET', 'Budgets'), api('GET', 'Utilities/ExpectedNames')])
  budgets.value = b
  expectedNames.value = names
}

const groups = computed(() => CATEGORIES.map(category => {
  const items = budgets.value
    .filter(b => b.category === category)
    .sort((a, b) => a.name.localeCompare(b.name))
  return { category, items, total: items.reduce((sum, b) => sum + b.amount, 0) }
}))
const grandTotal = computed(() => budgets.value.reduce((sum, b) => sum + b.amount, 0))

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

onMounted(load)
</script>

<template>
  <section>
    <h2>Manage Budgets</h2>

    <form class="card form-grid" @submit.prevent="save">
      <h3>{{ form.id ? 'Edit expected cost' : 'Add expected cost' }}</h3>
      <label>Category
        <select v-model="form.category">
          <option v-for="c in CATEGORIES" :key="c" :value="c">{{ c }}</option>
        </select>
      </label>
      <label>Name <input v-model="form.name" list="budget-names" required /></label>
      <datalist id="budget-names">
        <option v-for="n in expectedNames[form.category] ?? []" :key="n" :value="n" />
      </datalist>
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

    <p class="total">Total expected per month: <strong>{{ formatMoney(grandTotal) }}</strong></p>

    <div v-for="g in groups" :key="g.category" class="group">
      <h3>{{ g.category }} <span class="muted">— {{ formatMoney(g.total) }} / month</span></h3>
      <p v-if="!g.items.length" class="muted">None yet.</p>
      <table v-else>
        <thead>
          <tr><th>Name</th><th>Expected / month</th><th v-if="g.category === 'Subscription'">Auto-apply</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="b in g.items" :key="b.id">
            <td>{{ b.name }}</td>
            <td class="num">{{ formatMoney(b.amount) }}</td>
            <td v-if="g.category === 'Subscription'">
              <span v-if="b.automaticApplicationDay">
                Day {{ b.automaticApplicationDay }}<span v-if="b.automaticApplicationStart">, from {{ b.automaticApplicationStart }}</span>
              </span>
              <span v-else class="muted">off</span>
            </td>
            <td class="row-actions">
              <button @click="edit(b)">Edit</button>
              <button class="danger" @click="remove(b)">Delete</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>
