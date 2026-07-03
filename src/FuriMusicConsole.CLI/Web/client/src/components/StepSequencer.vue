<template>
  <div class="bg-slate-900/65 backdrop-blur border border-white/8 p-6 rounded-2xl shadow-lg overflow-x-auto flex-1 flex flex-col justify-between min-h-[480px]">
    <div class="flex justify-between items-center mb-4">
      <div class="flex items-center gap-4">
        <h2 class="text-lg font-bold text-slate-200">Step Sequencer Pattern</h2>
        <!-- Playback / Edit Controls -->
        <div class="flex gap-2 items-center">
          <button @click="togglePlay" class="px-3 py-1 bg-cyan-600 hover:bg-cyan-500 text-white rounded text-xs font-bold transition-all cursor-pointer">
            {{ isPlaying ? 'Pause' : 'Play' }}
          </button>
          <button @click="restartPlayback" class="px-3 py-1 bg-amber-600 hover:bg-amber-500 text-white rounded text-xs font-bold transition-all cursor-pointer">
            Restart
          </button>
          <button @click="clearPattern" class="px-3 py-1 bg-slate-800 hover:bg-slate-700 border border-white/10 text-white rounded text-xs font-bold transition-all cursor-pointer">
            Clear
          </button>

          <!-- Export Dropdown -->
          <div class="relative inline-block text-left" ref="dropdownRef">
            <button @click="toggleDropdown" 
                    class="px-3 py-1 bg-slate-800 hover:bg-slate-700 border border-white/10 text-white rounded text-xs font-bold transition-all cursor-pointer inline-flex items-center gap-1">
              Export
              <svg class="w-3.5 h-3.5 text-slate-400 transition-transform duration-200" :class="{ 'rotate-180': isOpen }" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M19 9l-7 7-7-7" />
              </svg>
            </button>
            <Transition
              enter-active-class="transition duration-100 ease-out"
              enter-from-class="transform scale-95 opacity-0"
              enter-to-class="transform scale-100 opacity-100"
              leave-active-class="transition duration-75 ease-in"
              leave-from-class="transform scale-100 opacity-100"
              leave-to-class="transform scale-95 opacity-0"
            >
              <div v-if="isOpen" 
                   class="absolute left-0 mt-2 w-40 rounded-lg bg-slate-900 border border-white/10 shadow-xl z-50 py-1">
                <button @click="exportWav" class="w-full text-left px-4 py-2 text-xs text-slate-200 hover:bg-white/5 transition font-semibold cursor-pointer">
                  Export WAV
                </button>
                <button @click="exportDsl" class="w-full text-left px-4 py-2 text-xs text-slate-200 hover:bg-white/5 transition font-semibold cursor-pointer">
                  Export DSL
                </button>
              </div>
            </Transition>
          </div>
        </div>
      </div>
      <span class="text-xs text-slate-500">A-Minor Pentatonic Scale</span>
    </div>

    <div class="flex-1 flex flex-col justify-between">
      <div class="grid gap-1.5 select-none min-w-[700px]" :style="{ gridTemplateColumns: '4.5rem repeat(' + steps.length + ', minmax(0, 1fr))' }">
        <!-- Header Row -->
        <div class="text-slate-500 text-xs font-bold font-mono flex items-center pr-2">Note</div>
        <div v-for="s in steps.length" :key="s - 1"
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
          <div v-for="s in steps.length" :key="s - 1"
               @click="toggleStep(s - 1, note)"
               class="h-9 rounded cursor-pointer transition-all border border-white/5 step-cell"
               :class="{
                 'bg-purple-500 shadow-[0_0_12px_#a855f7,0_0_4px_#a855f7]': steps[s - 1] === note,
                 'bg-slate-900/60 hover:bg-slate-800/80': steps[s - 1] !== note,
                 'border-l-2 border-l-cyan-400 border-r-2 border-r-cyan-400 bg-cyan-400/5': currentStepIndex === s - 1
               }">
          </div>
        </template>

        <!-- Rest Row -->
        <div class="text-xs font-mono font-semibold flex items-center pr-2 text-slate-400">Rest (r)</div>
        <div v-for="s in steps.length" :key="'rest-' + (s - 1)"
             @click="toggleStep(s - 1, 'r')"
             class="h-9 rounded cursor-pointer transition-all border border-white/5 step-cell"
             :class="{
               'bg-slate-700/50 border-slate-600': steps[s - 1] === 'r',
               'bg-slate-900/60 hover:bg-slate-800/80': steps[s - 1] !== 'r',
               'border-l-2 border-l-cyan-400 border-r-2 border-r-cyan-400 bg-cyan-400/5': currentStepIndex === s - 1
             }">
        </div>

        <!-- Slot Rows -->
        <template v-for="slotIndex in 8" :key="'slot-' + (slotIndex - 1)">
          <div @dblclick="editSlot(slotIndex - 1)" class="text-xs font-mono font-semibold flex items-center pr-2 text-amber-500 cursor-pointer hover:underline select-none">Slot {{ slotIndex - 1 }}</div>
          <div v-for="s in steps.length" :key="s - 1"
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
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { store, fetchLiveDsl } from '../store'

const emit = defineEmits(['select-tab'])

const pentatonicScale = ["C6", "A5", "G5", "E5", "D5", "C5", "A4", "G4", "E4", "D4", "C4", "A3"]

const steps = computed(() => store.state.steps)
const currentStepIndex = computed(() => store.state.currentStepIndex)
const isPlaying = computed(() => store.state.isPlaying)

const isOpen = ref(false)
const dropdownRef = ref<HTMLElement | null>(null)

function toggleStep(stepIndex: number, note: string) {
  store.toggleStep(stepIndex, note)
}

function togglePlay() {
  if (isPlaying.value) {
    store.pause()
  } else {
    store.play()
  }
}

async function restartPlayback() {
  await store.stop()
  await store.play()
}

function clearPattern() {
  store.clearPattern()
}

function toggleDropdown() {
  isOpen.value = !isOpen.value
}

function exportWav() {
  isOpen.value = false
  window.location.href = '/api/export?type=wav'
}

function exportDsl() {
  isOpen.value = false
  window.location.href = '/api/export?type=dsl'
}

async function editSlot(slotIdx: number) {
  store.setCurrentEditedSlot(slotIdx)
  await fetchLiveDsl(slotIdx)
  emit('select-tab', 'editor')
}

// Click outside handler
function handleClickOutside(event: MouseEvent) {
  if (dropdownRef.value && !dropdownRef.value.contains(event.target as Node)) {
    isOpen.value = false
  }
}

onMounted(() => {
  document.addEventListener('click', handleClickOutside)
})

onUnmounted(() => {
  document.removeEventListener('click', handleClickOutside)
})
</script>
