<script setup>
import { onMounted } from 'vue'
import { state, api, dismissError, goOffline, isApiOnline, loadCheckins, whenBackOnline } from './api.js'
import LoginView from './views/LoginView.vue'
import DashboardView from './views/DashboardView.vue'
import ResourcesView from './views/ResourcesView.vue'
import BudgetsView from './views/BudgetsView.vue'
import ExpensesView from './views/ExpensesView.vue'

const navItems = [
  { view: 'dashboard', label: 'Dashboard' },
  { view: 'resources', label: 'Manage Resources' },
  { view: 'budgets', label: 'Manage Budgets' },
  { view: 'expenses', label: 'Manage Expenses' }
]

// Page load: find out whether the auth cookie is still good, then load the check-ins.
async function start() {
  if (!(await isApiOnline())) {
    // Polls until the API answers, then runs start() again.
    whenBackOnline(start)
    goOffline()
    return
  }
  try {
    await api('POST', 'Auth/Refresh', { quiet401: true })
    state.loggedIn = true
    await loadCheckins()
  } catch {
    // Not logged in (state.loggedIn is now false) or an error already shown in the ribbon.
  }
}

async function onLoggedIn() {
  state.loggedIn = true
  state.loginNote = ''
  state.errors = state.errors.filter(e => e.message !== 'Invalid username or password.')
  state.view = 'dashboard'
  await loadCheckins()
}

async function logout() {
  try { await api('POST', 'Auth/Logout') } catch { /* shown in the ribbon */ }
  state.loggedIn = false
  state.loginNote = ''
  state.checkins = []
}

onMounted(start)
</script>

<template>
  <div class="app">
    <header class="ribbons">
      <div class="ribbon title-ribbon">Financial Tracking</div>

      <div v-if="state.loggedIn && state.checkins.length" class="ribbon checkin-ribbon" @click="state.view = 'resources'">
        Check-in due:
        <span v-for="r in state.checkins" :key="r.id" class="checkin-item">{{ r.name }}</span>
        <span class="hint">(open Manage Resources)</span>
      </div>

      <div v-if="state.offline && !state.offlineDismissed" class="ribbon error-ribbon">
        <span>The API is offline or unreachable. Retrying in the background…</span>
        <button class="dismiss" title="Dismiss" @click="state.offlineDismissed = true">×</button>
      </div>
      <div v-for="error in state.errors" :key="error.message" class="ribbon error-ribbon">
        <span>{{ error.message }}<span v-if="error.count > 1" class="count"> (×{{ error.count }})</span></span>
        <button class="dismiss" title="Dismiss" @click="dismissError(error)">×</button>
      </div>
    </header>

    <div class="body">
      <nav v-if="state.loggedIn" class="nav">
        <button
          v-for="item in navItems"
          :key="item.view"
          :class="{ active: state.view === item.view }"
          @click="state.view = item.view">
          {{ item.label }}
        </button>
        <button class="logout" @click="logout">Logout</button>
      </nav>

      <main class="main">
        <p v-if="state.loggedIn === null" class="muted">Connecting…</p>
        <LoginView v-else-if="!state.loggedIn" @logged-in="onLoggedIn" />
        <template v-else>
          <DashboardView v-if="state.view === 'dashboard'" />
          <ResourcesView v-if="state.view === 'resources'" />
          <BudgetsView v-if="state.view === 'budgets'" />
          <ExpensesView v-if="state.view === 'expenses'" />
        </template>
      </main>
    </div>
  </div>
</template>
