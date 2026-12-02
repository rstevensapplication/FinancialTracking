<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { api, CATEGORIES, firstOfMonth, formatMoney, isoMonth, today } from '../api.js'

const expenses = ref([])
const expectedNames = ref({})
const searching = ref(false)

const search = reactive({ category: '', name: '', start: firstOfMonth(isoMonth(new Date())), end: '' })

const blankForm = () => ({ id: null, category: 'Bill', name: '', description: '', amount: '', entryDate: today() })
const form = reactive(blankForm())
const reset = () => Object.assign(form, blankForm())

const total = computed(() => expenses.value.reduce((sum, e) => sum + e.amount, 0))

async function runSearch() {
  searching.value = true
  try {
    const results = await api('GET', 'Expenses/Search', { query: { ...search, name: search.name.trim() } })
    expenses.value = results.sort((a, b) => (b.entryDate ?? '').localeCompare(a.entryDate ?? ''))
  } catch {
    // Shown in the error ribbon.
  } finally {
    searching.value = false
  }
}

async function loadNames() {
  expectedNames.value = await api('GET', 'Utilities/ExpectedNames')
}

async function save() {
  const body = {
    category: form.category,
    name: form.name.trim(),
    description: form.description,
    amount: Number(form.amount),
    entryDate: form.entryDate || null
  }
  if (form.id) await api('PUT', 'Expenses', { body: { ...body, id: form.id } })
  else await api('POST', 'Expenses', { body: [body] })
  reset()
  await Promise.all([runSearch(), loadNames()])
}

function edit(e) {
  Object.assign(form, { id: e.id, category: e.category, name: e.name, description: e.description, amount: e.amount, entryDate: e.entryDate })
}

async function remove(e) {
  if (!confirm(`Delete "${e.name}: ${e.description}" (${formatMoney(e.amount)})?`)) return
  await api('DELETE', `Expenses/${e.id}`)
  if (form.id === e.id) reset()
  await runSearch()
}

onMounted(() => Promise.all([runSearch(), loadNames()]))
</script>

<template>
  <section>
    <h2>Manage Expenses</h2>

    <form class="card form-grid" @submit.prevent="save">
      <h3>{{ form.id ? 'Edit expense' : 'Add expense' }}</h3>
      <label>Category
        <select v-model="form.category">
          <option v-for="c in CATEGORIES" :key="c" :value="c">{{ c }}</option>
        </select>
      </label>
      <label>Name <input v-model="form.name" list="expense-names" required /></label>
      <datalist id="expense-names">
        <option v-for="n in expectedNames[form.category] ?? []" :key="n" :value="n" />
      </datalist>
      <label>Description <input v-model="form.description" required /></label>
      <label>Amount <input v-model="form.amount" type="number" step="0.01" required /></label>
      <label>Date <input v-model="form.entryDate" type="date" :required="!!form.id" /></label>
      <div class="actions">
        <button type="submit">{{ form.id ? 'Save' : 'Add' }}</button>
        <button v-if="form.id" type="button" @click="reset">Cancel</button>
      </div>
    </form>

    <form class="toolbar" @submit.prevent="runSearch">
      <label>Category
        <select v-model="search.category">
          <option value="">Any</option>
          <option v-for="c in CATEGORIES" :key="c" :value="c">{{ c }}</option>
        </select>
      </label>
      <label>Name <input v-model="search.name" list="search-names" /></label>
      <datalist id="search-names">
        <option v-for="n in search.category ? expectedNames[search.category] ?? [] : Object.values(expectedNames).flat()" :key="n" :value="n" />
      </datalist>
      <label>From <input v-model="search.start" type="date" /></label>
      <label>To <input v-model="search.end" type="date" /></label>
      <button type="submit" :disabled="searching">Search</button>
    </form>

    <p v-if="!expenses.length" class="muted">No expenses match.</p>
    <template v-else>
      <p class="total">{{ expenses.length }} expenses, total <strong>{{ formatMoney(total) }}</strong></p>
      <table>
        <thead>
          <tr><th>Date</th><th>Category</th><th>Name</th><th>Description</th><th>Amount</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="e in expenses" :key="e.id">
            <td>{{ e.entryDate }}</td>
            <td>{{ e.category }}</td>
            <td>{{ e.name }}</td>
            <td>{{ e.description }}</td>
            <td class="num">{{ formatMoney(e.amount) }}</td>
            <td class="row-actions">
              <button @click="edit(e)">Edit</button>
              <button class="danger" @click="remove(e)">Delete</button>
            </td>
          </tr>
        </tbody>
      </table>
    </template>
  </section>
</template>
