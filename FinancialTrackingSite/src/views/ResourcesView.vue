<script setup>
import { onActivated, reactive, ref } from 'vue'
import { api, formatDateTime, formatMoney } from '../api.js'

const resources = ref([])
const checkinAmounts = reactive({})
const blankForm = () => ({ id: null, name: '', income: 0, checkInDays: 30 })
const form = reactive(blankForm())

async function load() {
  resources.value = await api('GET', 'Resources')
}

// Same rule as the API: never checked in, or last check-in + interval falls on or before today.
function isDue(r) {
  if (!r.lastCheckin) return true
  const due = new Date(r.lastCheckin)
  due.setHours(0, 0, 0, 0)
  due.setDate(due.getDate() + r.checkInDays)
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  return due <= today
}

async function save() {
  const body = { name: form.name, income: Number(form.income), checkInDays: Number(form.checkInDays) }
  if (form.id) await api('PUT', 'Resources', { body: { ...body, id: form.id } })
  else await api('POST', 'Resources', { body })
  Object.assign(form, blankForm())
  await load()
}

function edit(r) {
  Object.assign(form, { id: r.id, name: r.name, income: r.income, checkInDays: r.checkInDays })
}

async function remove(r) {
  if (!confirm(`Delete resource "${r.name}" and all its check-ins?`)) return
  await api('DELETE', `Resources/${r.id}`)
  if (form.id === r.id) Object.assign(form, blankForm())
  await load()
}

async function checkIn(r) {
  const amount = checkinAmounts[r.id]
  if (amount === undefined || amount === '') return
  await api('POST', `Resources/Checkin/${r.id}`, { query: { amount } })
  delete checkinAmounts[r.id]
  await load()
}

onActivated(load)
</script>

<template>
  <section>
    <h2>Manage Resources</h2>

    <form class="card form-grid" @submit.prevent="save">
      <h3>{{ form.id ? 'Edit resource' : 'Add resource' }}</h3>
      <label>Name <input v-model="form.name" required /></label>
      <label>Expected monthly income <input v-model="form.income" type="number" min="0" step="0.01" required /></label>
      <label>Check-in every (days) <input v-model="form.checkInDays" type="number" min="1" max="365" required /></label>
      <div class="actions">
        <button type="submit">{{ form.id ? 'Save' : 'Add' }}</button>
        <button v-if="form.id" type="button" @click="Object.assign(form, blankForm())">Cancel</button>
      </div>
    </form>

    <p v-if="!resources.length" class="muted">No resources yet.</p>
    <table v-else>
      <thead>
        <tr>
          <th>Name</th><th>Income / month</th><th>Check-in every</th><th>Balance</th><th>Last check-in</th>
          <th>New balance</th><th></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="r in resources" :key="r.id" :class="{ due: isDue(r) }">
          <td>{{ r.name }} <span v-if="isDue(r)" class="badge">check-in due</span></td>
          <td class="num">{{ formatMoney(r.income) }}</td>
          <td class="num">{{ r.checkInDays }} days</td>
          <td class="num">{{ formatMoney(r.amount) }}</td>
          <td>{{ formatDateTime(r.lastCheckin) || 'never' }}</td>
          <td>
            <form class="inline" @submit.prevent="checkIn(r)">
              <input v-model="checkinAmounts[r.id]" type="number" step="0.01" placeholder="0.00" />
              <button type="submit">Check in</button>
            </form>
          </td>
          <td class="row-actions">
            <button @click="edit(r)">Edit</button>
            <button class="danger" @click="remove(r)">Delete</button>
          </td>
        </tr>
      </tbody>
    </table>
  </section>
</template>
