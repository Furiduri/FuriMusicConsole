<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl flex flex-col gap-4 shadow-lg">
    <h2 class="text-lg font-bold text-slate-200 flex items-center gap-2">
      <span>📈</span> ADSR Envelope
    </h2>
    
    <div>
      <div class="flex justify-between text-xs mb-1">
        <span class="text-slate-400">Attack (s)</span>
        <span class="font-mono text-purple-400">{{ adsr.attack.toFixed(2) }}</span>
      </div>
      <input type="range" min="0" max="2" step="0.05" :value="adsr.attack" @input="e => updateAdsr('attack', e)"
             class="w-full h-1 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-purple-500">
    </div>

    <div>
      <div class="flex justify-between text-xs mb-1">
        <span class="text-slate-400">Decay (s)</span>
        <span class="font-mono text-purple-400">{{ adsr.decay.toFixed(2) }}</span>
      </div>
      <input type="range" min="0" max="2" step="0.05" :value="adsr.decay" @input="e => updateAdsr('decay', e)"
             class="w-full h-1 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-purple-500">
    </div>

    <div>
      <div class="flex justify-between text-xs mb-1">
        <span class="text-slate-400">Sustain Level</span>
        <span class="font-mono text-purple-400">{{ adsr.sustain.toFixed(2) }}</span>
      </div>
      <input type="range" min="0" max="1" step="0.05" :value="adsr.sustain" @input="e => updateAdsr('sustain', e)"
             class="w-full h-1 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-purple-500">
    </div>

    <div>
      <div class="flex justify-between text-xs mb-1">
        <span class="text-slate-400">Release (s)</span>
        <span class="font-mono text-purple-400">{{ adsr.release.toFixed(2) }}</span>
      </div>
      <input type="range" min="0" max="2" step="0.05" :value="adsr.release" @input="e => updateAdsr('release', e)"
             class="w-full h-1 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-purple-500">
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { store } from '../store'

const adsr = computed(() => store.state.adsr)

function updateAdsr(field: 'attack' | 'decay' | 'sustain' | 'release', e: Event) {
  const val = parseFloat((e.target as HTMLInputElement).value)
  const current = { ...adsr.value }
  current[field] = val
  store.setAdsr(current.attack, current.decay, current.sustain, current.release)
}
</script>
