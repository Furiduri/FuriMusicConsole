<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl shadow-lg overflow-x-auto flex-1 flex flex-col justify-between min-h-[480px]">
    <div class="flex justify-between items-center mb-4">
      <h2 class="text-lg font-bold text-slate-200">Step Sequencer Pattern</h2>
      <span class="text-xs text-slate-500">A-Minor Pentatonic Scale</span>
    </div>

    <div class="flex-1 flex flex-col justify-between">
      <div class="grid gap-1.5 select-none min-w-[700px]" style="grid-template-columns: 4.5rem repeat(16, minmax(0, 1fr))">
        <!-- Header Row -->
        <div class="text-slate-500 text-xs font-bold font-mono flex items-center pr-2">Note</div>
        <div v-for="s in 16" :key="s - 1"
             class="text-center text-xs font-mono font-bold py-1 transition-all"
             :class="{
               'text-cyan-400 scale-110 font-bold': currentStepIndex === s - 1,
               'text-slate-500': currentStepIndex !== s - 1
             }">
          {{ (s - 1).toString().padStart(2, '0') }}
        </div>

        <!-- Note Rows -->
        <template v-for="note in pentatonicScale" :key="note">
          <div class="text-xs font-mono font-semibold flex items-center pr-2 text-slate-400">{{ note }}</div>
          <div v-for="s in 16" :key="s - 1"
               @click="toggleStep(s - 1, note)"
               class="h-9 rounded cursor-pointer transition-all border border-white/5 step-cell"
               :class="{
                 'bg-purple-500 shadow-[0_0_12px_#a855f7,0_0_4px_#a855f7]': steps[s - 1] === note,
                 'bg-slate-900/60 hover:bg-slate-800/80': steps[s - 1] !== note,
                 'border-l-2 border-l-cyan-400 border-r-2 border-r-cyan-400 bg-cyan-400/5': currentStepIndex === s - 1
               }">
          </div>
        </template>

        <!-- Slot Rows -->
        <template v-for="slotIndex in 8" :key="'slot-' + (slotIndex - 1)">
          <div class="text-xs font-mono font-semibold flex items-center pr-2 text-amber-500">Slot {{ slotIndex - 1 }}</div>
          <div v-for="s in 16" :key="s - 1"
               @click="toggleStep(s - 1, 'slot(' + (slotIndex - 1) + ')')"
               class="h-9 rounded cursor-pointer transition-all border border-white/5 step-cell"
               :class="{
                 'bg-amber-500 shadow-[0_0_12px_#f59e0b,0_0_4px_#f59e0b]': steps[s - 1] === 'slot(' + (slotIndex - 1) + ')',
                 'bg-slate-900/60 hover:bg-slate-850/80': steps[s - 1] !== 'slot(' + (slotIndex - 1) + ')',
                 'border-l-2 border-l-cyan-400 border-r-2 border-r-cyan-400 bg-cyan-400/5': currentStepIndex === s - 1
               }">
          </div>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { store } from '../store'

const pentatonicScale = ["C6", "A5", "G5", "E5", "D5", "C5", "A4", "G4", "E4", "D4", "C4", "A3"]

const steps = computed(() => store.state.steps)
const currentStepIndex = computed(() => store.state.currentStepIndex)

function toggleStep(stepIndex: number, note: string) {
  store.toggleStep(stepIndex, note)
}
</script>
