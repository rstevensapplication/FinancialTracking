import { createApp } from 'vue'
import App from './App.vue'
import { ApiError } from './api.js'
import './style.css'

// api() has already shown its errors in the error ribbon, so a failed call that nobody caught is not an extra problem.
window.addEventListener('unhandledrejection', event => {
  if (event.reason instanceof ApiError) event.preventDefault()
})

createApp(App).mount('#app')
