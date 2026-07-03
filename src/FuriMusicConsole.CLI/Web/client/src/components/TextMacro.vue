<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl shadow-lg flex gap-4 items-center flex-wrap">
    <div class="flex-1 min-w-[200px]">
      <label class="block text-sm font-semibold text-slate-300 mb-1.5">Text-to-Sound Macro Generator</label>
      <input type="text" v-model="textMacro" @keyup.enter="generateMacro" placeholder="Type text to program melodic pentatonic loops..."
             class="w-full bg-slate-900 border border-white/10 rounded-lg px-4 py-2 text-sm text-slate-100 outline-none focus:border-cyan-400">
    </div>
    <button @click="generateMacro" class="self-end bg-gradient-to-r from-purple-500 to-pink-500 hover:from-purple-600 hover:to-pink-600 px-6 py-2 rounded-lg text-sm font-bold tracking-wide uppercase transition shadow-lg shadow-purple-500/20 cursor-pointer">
      Generate
    </button>
    <button @click="clearPattern" class="self-end bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition cursor-pointer">
      Clear
    </button>
    <button @click="exportWav" class="self-end bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition cursor-pointer">
      Export WAV
    </button>
    <button @click="exportDsl" class="self-end bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition cursor-pointer">
      Export DSL
    </button>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { store } from '../store'

const textMacro = ref('')

function generateMacro() {
  if (!textMacro.value) return
  store.generateMacro(textMacro.value)
  textMacro.value = ''
}

function clearPattern() {
  store.clearPattern()
}

function exportWav() {
  window.location.href = '/api/export?type=wav'
}

function exportDsl() {
  window.location.href = '/api/export?type=dsl'
}
</script>
