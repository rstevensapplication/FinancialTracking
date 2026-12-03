<script setup>
// A name picker: a dropdown of known names plus "Other…", which shows a text box for a new name.
import { computed, nextTick, ref, watch } from 'vue'

const props = defineProps({
  options: { type: Array, default: () => [] },
  // Label of a first option meaning "no name" (e.g. "Any" for a search). Without it the user must choose.
  emptyLabel: { type: String, default: '' },
  required: { type: Boolean, default: false }
})
const model = defineModel({ type: String, default: '' })

const OTHER = Symbol('other')
const otherMode = ref(false)
const textInput = ref(null)

const names = computed(() => [...new Set(props.options)].sort((a, b) => a.localeCompare(b)))

// A name that isn't in the list (an older expense, or after a category change) is shown under "Other…"
// so it is never lost. A cleared value (form reset) goes back to the dropdown.
watch([model, names], ([value]) => {
  if (!value) otherMode.value = false
  else if (!names.value.includes(value)) otherMode.value = true
}, { immediate: true })

const selectValue = computed({
  get: () => (otherMode.value ? OTHER : model.value),
  set: value => {
    if (value === OTHER) {
      otherMode.value = true
      model.value = ''
      nextTick(() => textInput.value?.focus())
    } else {
      otherMode.value = false
      model.value = value
    }
  }
})
</script>

<template>
  <span class="name-select">
    <select v-model="selectValue" :required="required && !otherMode">
      <option value="" :disabled="!emptyLabel">{{ emptyLabel || 'Choose…' }}</option>
      <option v-for="n in names" :key="n" :value="n">{{ n }}</option>
      <option :value="OTHER">Other…</option>
    </select>
    <input v-if="otherMode" ref="textInput" v-model="model" placeholder="New name" :required="required" />
  </span>
</template>

<style scoped>
.name-select { display: flex; gap: 6px; }
</style>
