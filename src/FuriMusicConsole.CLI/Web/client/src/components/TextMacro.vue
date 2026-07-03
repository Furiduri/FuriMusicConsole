<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl shadow-lg flex gap-4 items-center flex-wrap">
    <div class="flex-1 min-w-[200px]">
      <label class="block text-sm font-semibold text-slate-300 mb-1.5">Text-to-Sound Macro Generator</label>
      <input type="text" v-model="textMacro" @keyup.enter="generateMacro" placeholder="Type text to program melodic pentatonic loops..."
             class="w-full bg-slate-900 border border-white/10 rounded-lg px-4 py-2 text-sm text-slate-100 outline-none focus:border-cyan-400">
    </div>
    
    <div class="flex flex-col">
      <label class="block text-sm font-semibold text-slate-300 mb-1.5">Target</label>
      <select v-model="macroTarget" class="bg-slate-900 border border-white/10 rounded-lg px-3 py-2 text-sm text-slate-100 outline-none focus:border-cyan-400 min-w-[120px]">
        <option value="master">Master</option>
        <option v-for="i in 8" :key="i - 1" :value="`slot_${i - 1}`">Slot {{ i - 1 }}</option>
      </select>
    </div>

    <button @click="generateMacro" class="self-end bg-gradient-to-r from-purple-500 to-pink-500 hover:from-purple-600 hover:to-pink-600 px-6 py-2 rounded-lg text-sm font-bold tracking-wide uppercase transition shadow-lg shadow-purple-500/20 cursor-pointer">
      Generate
    </button>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { store } from '../store'

const textMacro = ref('')
const macroTarget = ref('master')

function generateMacro() {
  if (!textMacro.value) return
  store.generateMacro(textMacro.value, macroTarget.value)
  textMacro.value = ''
}
</script>
