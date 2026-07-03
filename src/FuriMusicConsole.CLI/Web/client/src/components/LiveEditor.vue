<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl shadow-lg flex flex-col gap-4">
    <div class="flex justify-between items-center">
      <div class="flex items-center gap-4">
        <h2 class="text-lg font-bold text-slate-200 flex items-center gap-2">
          <span>📝</span> {{ editorTitle }}
        </h2>
        <button v-if="currentEditedSlot !== null" @click="backToMaster" class="px-3 py-1 bg-slate-800 hover:bg-slate-700 text-slate-300 text-xs font-bold rounded uppercase transition cursor-pointer">
          Volver a Master
        </button>
      </div>
      <button @click="save" :disabled="saving"
              class="bg-gradient-to-r from-cyan-500 to-blue-500 hover:from-cyan-600 hover:to-blue-600 disabled:from-slate-700 disabled:to-slate-800 disabled:cursor-not-allowed px-5 py-1.5 rounded-lg text-sm font-bold tracking-wide uppercase transition shadow-lg shadow-cyan-500/20 cursor-pointer">
        {{ saving ? 'Saving...' : 'Save & Compile' }}
      </button>
    </div>

    <div class="relative">
      <textarea v-model="localDsl" rows="12"
                :class="[
                  'w-full bg-slate-950 text-slate-100 font-mono text-sm p-4 rounded-lg border outline-none resize-y transition-colors duration-200',
                  validationErrors.length > 0
                    ? 'border-red-500/80 focus:border-red-500/80 focus:ring-red-500/80 ring-1 ring-red-500/80'
                    : 'border-white/10 focus:border-cyan-400 focus:ring-1 focus:ring-cyan-400'
                ]"
                @blur="save"
                @keydown.enter="handleEnter"
                placeholder="# Live DSL Sequence Code&#10;bpm 120&#10;volume 0.8&#10;oscillator sine&#10;adsr 0.1 0.2 0.8 0.3&#10;step 0 C4"></textarea>
    </div>

    <!-- Validation Errors Block -->
    <div v-if="validationErrors.length > 0" class="bg-red-950/40 border border-red-800/50 rounded-lg p-4 flex flex-col gap-1.5">
      <div class="text-red-400 text-sm font-bold flex items-center gap-1.5">
        <span>⚠️</span> Compilation/Validation Errors:
      </div>
      <ul class="list-disc pl-5 text-xs text-red-300 font-mono space-y-1">
        <li v-for="(err, idx) in validationErrors" :key="idx">{{ err }}</li>
      </ul>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { store, fetchLiveDsl, saveLiveDsl } from '../store'

const localDsl = ref('')
const saving = ref(false)

const validationErrors = computed(() => store.state.validationErrors)
const currentEditedSlot = computed(() => store.state.currentEditedSlot)
const liveDslStoreValue = computed(() => store.state.liveDsl)

const editorTitle = computed(() => {
  return currentEditedSlot.value !== null 
    ? `Slot ${currentEditedSlot.value} Editor` 
    : 'Live DSL Editor (live.txt)'
})

// Keep editor content synchronized when the active tab/target changes from slot clicks
watch(liveDslStoreValue, (newVal) => {
  localDsl.value = newVal
})

onMounted(async () => {
  const dsl = await fetchLiveDsl()
  localDsl.value = dsl
})

async function save() {
  saving.value = true
  try {
    await saveLiveDsl(localDsl.value)
  } finally {
    saving.value = false
  }
}

function handleEnter(e: KeyboardEvent) {
  if (!e.shiftKey) {
    e.preventDefault()
    save()
  }
}

async function backToMaster() {
  await store.resetToMasterDsl()
}
</script>
