<template>
  <div class="bg-slate-950 text-slate-100 min-h-screen font-sans bg-[radial-gradient(at_top,var(--tw-gradient-stops))] from-slate-900 via-slate-950 to-black">
    <div class="max-w-7xl mx-auto px-4 py-8">
      <header class="flex justify-between items-center mb-8 pb-4 border-b border-white/5">
        <div>
          <h1 class="text-3xl font-extrabold tracking-tight bg-gradient-to-r from-purple-400 via-pink-500 to-cyan-400 bg-clip-text text-transparent">
            Furi Music Console
          </h1>
          <p class="text-sm text-slate-400">Embedded Hardware Synth Controller</p>
        </div>
        <div class="flex items-center gap-2">
          <span class="h-2.5 w-2.5 rounded-full bg-emerald-500 animate-pulse"></span>
          <span class="text-xs font-semibold text-emerald-400 tracking-wider uppercase">Connected via SSE</span>
        </div>
      </header>

      <div class="grid grid-cols-1 lg:grid-cols-4 gap-6">
        <!-- Controls Sidebar -->
        <div class="lg:col-span-1 flex flex-col gap-6">
          <MasterSettings />
          <AdsrEnvelope />
        </div>

        <!-- Main Panel -->
        <div class="lg:col-span-3 flex flex-col gap-6">
          <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
            <SoundBank />
            <LiveEditor />
          </div>
          <TextMacro />
          <StepSequencer />
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import { setupSse, closeSse } from './store'
import MasterSettings from './components/MasterSettings.vue'
import AdsrEnvelope from './components/AdsrEnvelope.vue'
import SoundBank from './components/SoundBank.vue'
import TextMacro from './components/TextMacro.vue'
import StepSequencer from './components/StepSequencer.vue'
import LiveEditor from './components/LiveEditor.vue'

onMounted(() => {
  setupSse()
})

onUnmounted(() => {
  closeSse()
})
</script>

<style scoped>
</style>
