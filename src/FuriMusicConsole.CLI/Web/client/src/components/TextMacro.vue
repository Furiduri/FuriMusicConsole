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

    <!-- Dropdown Menu for Exports -->
    <div class="relative inline-block text-left self-end" ref="dropdownRef">
      <button @click="toggleDropdown" 
              class="bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition cursor-pointer inline-flex items-center gap-1">
        Export
        <svg class="w-4 h-4 text-slate-400 transition-transform duration-200" :class="{ 'rotate-180': isOpen }" fill="none" stroke="currentColor" viewBox="0 0 24 24">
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
             class="absolute right-0 bottom-full mb-2 w-40 rounded-lg bg-slate-900 border border-white/10 shadow-xl z-50 py-1">
          <button @click="exportWav" class="w-full text-left px-4 py-2 text-sm text-slate-200 hover:bg-white/5 transition font-semibold cursor-pointer">
            Export WAV
          </button>
          <button @click="exportDsl" class="w-full text-left px-4 py-2 text-sm text-slate-200 hover:bg-white/5 transition font-semibold cursor-pointer">
            Export DSL
          </button>
        </div>
      </Transition>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue'
import { store } from '../store'

const textMacro = ref('')
const isOpen = ref(false)
const dropdownRef = ref<HTMLElement | null>(null)

function generateMacro() {
  if (!textMacro.value) return
  store.generateMacro(textMacro.value)
  textMacro.value = ''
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
