<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl shadow-lg">
    <h2 class="text-xl font-bold text-slate-200 mb-4 flex items-center gap-2">
      <span>🎵</span> Sound Bank & Modifier Grid
    </h2>
    <div class="flex flex-col gap-2">
      <div v-for="i in 8" :key="i - 1" class="flex flex-wrap items-center gap-2 p-2 bg-slate-900/60 rounded-lg border border-white/5">
        <div class="w-16 text-xs font-mono font-bold text-slate-400">Slot {{ i - 1 }}</div>
        
        <input type="file" accept=".txt,.wav" class="hidden" :id="`file-input-${i - 1}`" @change="e => onFileChange(e, i - 1)">
        <button class="px-3 py-1 bg-slate-800 hover:bg-slate-700 text-xs font-bold rounded uppercase transition text-slate-300 cursor-pointer"
                @click="triggerFileInput(i - 1)">
          Import
        </button>

        <button class="px-3 py-1 bg-cyan-800 hover:bg-cyan-700 text-xs font-bold rounded uppercase transition text-slate-300 cursor-pointer"
                @click="editSlot(i - 1)">
          Editar
        </button>

        <button v-for="(mod, modIdx) in modifiers" :key="mod"
                class="px-3 py-1 bg-purple-900/40 hover:bg-purple-800/80 text-xs font-semibold rounded transition text-purple-200 border border-purple-800/50 cursor-pointer"
                @click="triggerSlot(i - 1, mod)">
          {{ modLabels[modIdx] }}
        </button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import axios from 'axios'
import { store, fetchLiveDsl } from '../store'

const emit = defineEmits(['select-tab'])

const modifiers = ["none", "reverse", "pitchup", "pitchdown", "highpass"]
const modLabels = ["Original", "Reverse", "Pitch Up", "Pitch Down", "High Pass"]

function triggerFileInput(index: number) {
  document.getElementById(`file-input-${index}`)?.click()
}

async function editSlot(slotIdx: number) {
  store.setCurrentEditedSlot(slotIdx)
  await fetchLiveDsl(slotIdx)
  emit('select-tab', 'editor')
}

async function onFileChange(e: Event, slotIdx: number) {
  const target = e.target as HTMLInputElement
  const file = target.files?.[0]
  if (!file) return

  try {
    const response = await axios.post(`/api/import?slot=${slotIdx}&filename=${encodeURIComponent(file.name)}`, file, {
      headers: {
        'Content-Type': 'application/octet-stream'
      }
    })
    if (response.data.status === 'ok') {
      alert(`Slot ${slotIdx} imported successfully!`)
    } else {
      alert(`Import failed: ${response.data.error}`)
    }
  } catch (err: any) {
    alert(`Import error: ${err.message}`)
  }
}

async function triggerSlot(slotIdx: number, modifier: string) {
  try {
    await axios.post('/api/grid/trigger', { slot: slotIdx, modifier })
  } catch (err) {
    console.error('Trigger failed', err)
  }
}
</script>
