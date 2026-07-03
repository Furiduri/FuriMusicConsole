<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl flex flex-col gap-5 shadow-lg">
    <h2 class="text-lg font-bold text-slate-200 flex items-center gap-2">
      <span>🎛️</span> Master Settings
    </h2>
    
    <div>
      <div class="flex justify-between text-sm mb-1.5">
        <span class="text-slate-400">Tempo (BPM)</span>
        <span class="font-mono text-cyan-400 font-bold">{{ bpm }}</span>
      </div>
      <input type="range" min="40" max="240" step="1" :value="bpm" @input="updateBpm"
             class="w-full h-1.5 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-cyan-400">
    </div>

    <div>
      <div class="flex justify-between text-sm mb-1.5">
        <span class="text-slate-400">Volume</span>
        <span class="font-mono text-cyan-400 font-bold">{{ volume.toFixed(2) }}</span>
      </div>
      <input type="range" min="0" max="1" step="0.02" :value="volume" @input="updateVolume"
             class="w-full h-1.5 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-cyan-400">
    </div>

    <div>
      <label class="block text-sm text-slate-400 mb-1.5">Oscillator Type</label>
      <select :value="oscillatorType" @change="updateOscillatorType"
              class="w-full bg-slate-900 border border-white/10 rounded-lg px-3 py-2 text-sm text-slate-200 outline-none focus:border-purple-500">
        <option value="sine">Sine Wave</option>
        <option value="square">Square Wave</option>
        <option value="triangle">Triangle Wave</option>
        <option value="sawtooth">Sawtooth Wave</option>
      </select>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { store } from '../store'

const bpm = computed(() => store.state.bpm)
const volume = computed(() => store.state.volume)
const oscillatorType = computed(() => store.state.oscillatorType)

function updateBpm(e: Event) {
  const val = parseFloat((e.target as HTMLInputElement).value)
  store.setBpm(val)
}

function updateVolume(e: Event) {
  const val = parseFloat((e.target as HTMLInputElement).value)
  store.setVolume(val)
}

function updateOscillatorType(e: Event) {
  const val = (e.target as HTMLSelectElement).value
  store.setOscillatorType(val)
}
</script>
