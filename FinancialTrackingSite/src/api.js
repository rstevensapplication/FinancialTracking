import { reactive } from 'vue'

// Shared app state. Views read and write this directly; there is no store library.
export const state = reactive({
  view: 'dashboard',
  // null until the first auth check has finished.
  loggedIn: null,
  loginNote: '',
  // { message, count } — identical messages are merged into one entry.
  errors: [],
  offline: false,
  offlineDismissed: false,
  // Resources due a check-in. Loaded on page load (and after login) only.
  checkins: []
})

export const CATEGORIES = ['Subscription', 'Bill', 'Emergency']

// Thrown by api() after the error has already been shown in the error ribbon.
// Unhandled ones are swallowed in main.js, so callers only need try/catch to run cleanup code.
export class ApiError extends Error {}

export function addError(message) {
  const existing = state.errors.find(e => e.message === message)
  if (existing) existing.count++
  else state.errors.push({ message, count: 1 })
}

export function dismissError(error) {
  state.errors.splice(state.errors.indexOf(error), 1)
}

let offlinePoll = null
let onBackOnline = null

export function whenBackOnline(callback) {
  onBackOnline = callback
}

export function goOffline() {
  if (!state.offline) state.offlineDismissed = false
  state.offline = true
  if (offlinePoll) return
  offlinePoll = setInterval(async () => {
    if (await isApiOnline()) {
      clearInterval(offlinePoll)
      offlinePoll = null
      state.offline = false
      const callback = onBackOnline
      onBackOnline = null
      callback?.()
    }
  }, 15000)
}

export async function isApiOnline() {
  try {
    const res = await fetch('/api/Utilities/CheckApiOnline')
    return res.ok
  } catch {
    return false
  }
}

async function errorMessage(res) {
  if (res.status === 404) return 'Not found. It may have been deleted; try reloading the list.'
  let body = null
  try { body = await res.json() } catch { /* not JSON */ }
  if (body?.errors) {
    // ValidationProblemDetails from [ApiController] model validation.
    return Object.entries(body.errors)
      .map(([field, messages]) => (field ? `${field}: ` : '') + [].concat(messages).join(' '))
      .join(' | ')
  }
  if (body?.message) return (body.memberName ? `${body.memberName}: ` : '') + body.message
  if (body?.title) return body.title
  return `Request failed (${res.status} ${res.statusText})`
}

/**
 * Calls the API at /api/{path}. Returns the parsed JSON body, or null for an empty body.
 * On failure it shows the error in the ribbon (or marks the API offline, or logs the user out on a 401)
 * and throws an ApiError.
 * options: { body, query, quiet401 } — quiet401 skips the "session expired" note (used for the startup check).
 */
export async function api(method, path, options = {}) {
  let url = `/api/${path}`
  if (options.query) {
    const params = new URLSearchParams()
    for (const [key, value] of Object.entries(options.query)) {
      if (value !== null && value !== undefined && value !== '') params.append(key, value)
    }
    const qs = params.toString()
    if (qs) url += `?${qs}`
  }

  const init = { method, credentials: 'same-origin', headers: {} }
  if (options.body !== undefined) {
    init.headers['Content-Type'] = 'application/json'
    init.body = JSON.stringify(options.body)
  }

  let res
  try {
    res = await fetch(url, init)
  } catch {
    goOffline()
    throw new ApiError('API offline')
  }

  if (res.status === 401) {
    if (path === 'Auth/Login') {
      addError('Invalid username or password.')
    } else {
      if (state.loggedIn && !options.quiet401) state.loginNote = 'Your session has expired. Please log in again.'
      state.loggedIn = false
    }
    throw new ApiError('Unauthorized')
  }

  // The dev server's proxy answers 5xx when the API is down, so check before reporting a server error.
  if (res.status >= 500 && !(await isApiOnline())) {
    goOffline()
    throw new ApiError('API offline')
  }

  if (!res.ok) {
    const message = await errorMessage(res)
    addError(message)
    throw new ApiError(message)
  }

  const text = await res.text()
  return text ? JSON.parse(text) : null
}

export async function loadCheckins() {
  state.checkins = await api('GET', 'Resources/Checkin')
}

// ---------- formatting helpers ----------

const money = new Intl.NumberFormat(undefined, { style: 'currency', currency: 'USD' })
export const formatMoney = value => (value === null || value === undefined ? '' : money.format(value))

const pad = n => String(n).padStart(2, '0')
export const isoDate = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
export const isoMonth = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}`
export const today = () => isoDate(new Date())

export function addMonths(monthValue, months) {
  const [y, m] = monthValue.split('-').map(Number)
  return isoMonth(new Date(y, m - 1 + months, 1))
}

export const firstOfMonth = monthValue => `${monthValue}-01`
export function lastOfMonth(monthValue) {
  const [y, m] = monthValue.split('-').map(Number)
  return isoDate(new Date(y, m, 0))
}

export const formatDateTime = value => (value ? new Date(value).toLocaleString() : '')
