<script setup>
import { ref } from 'vue'
import { state, api } from '../api.js'

const emit = defineEmits(['logged-in'])
const username = ref('')
const password = ref('')
const busy = ref(false)

async function login() {
  busy.value = true
  try {
    await api('POST', 'Auth/Login', { body: { username: username.value, password: password.value } })
    password.value = ''
    emit('logged-in')
  } catch {
    // Shown in the error ribbon.
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <section class="login">
    <h2>Log in</h2>
    <p v-if="state.loginNote" class="note">{{ state.loginNote }}</p>
    <form @submit.prevent="login">
      <label>Username <input v-model="username" autocomplete="username" required /></label>
      <label>Password <input v-model="password" type="password" autocomplete="current-password" required /></label>
      <button type="submit" :disabled="busy">Log in</button>
    </form>
  </section>
</template>
