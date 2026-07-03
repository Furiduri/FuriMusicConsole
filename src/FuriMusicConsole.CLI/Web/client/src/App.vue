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
          <span :class="[
            'h-2.5 w-2.5 rounded-full transition-all duration-300',
            connectionStatus === 'connected' ? 'bg-emerald-500 shadow-[0_0_8px_#10b981]' : '',
            connectionStatus === 'connecting' ? 'bg-amber-500 animate-pulse shadow-[0_0_8px_#f59e0b]' : '',
            connectionStatus === 'disconnected' ? 'bg-rose-500 shadow-[0_0_8px_#f43f5e]' : ''
          ]"></span>
          <span :class="[
            'text-xs font-semibold tracking-wider uppercase transition-colors duration-300',
            connectionStatus === 'connected' ? 'text-emerald-400' : '',
            connectionStatus === 'connecting' ? 'text-amber-400' : '',
            connectionStatus === 'disconnected' ? 'text-rose-400' : ''
          ]">
            {{ connectionStatus === 'connected' ? 'Connected via SSE' : connectionStatus === 'connecting' ? 'Connecting...' : 'Disconnected' }}
          </span>
        </div>
      </header>

      <div class="grid grid-cols-1 lg:grid-cols-4 gap-6">
        <!-- Sidebar Navigation & Card Panel -->
        <div class="lg:col-span-1 flex flex-col gap-4">
          <!-- Sidebar Tabs -->
          <nav class="flex flex-col gap-1 bg-slate-900/50 border border-white/5 p-2 rounded-xl">
            <button v-for="tab in tabs" :key="tab.id"
                    @click="activeTab = tab.id"
                    :class="[
                      'w-full text-left px-4 py-2 text-sm font-semibold rounded-lg transition-all cursor-pointer',
                      activeTab === tab.id
                        ? 'bg-gradient-to-r from-purple-500/25 to-cyan-500/25 text-cyan-300 border-l-2 border-cyan-400'
                        : 'text-slate-400 hover:bg-white/5 hover:text-slate-200'
                    ]">
              {{ tab.name }}
            </button>
          </nav>

          <!-- Component Container -->
          <div class="flex flex-col gap-4">
            <MasterSettings v-if="activeTab === 'master'" />
            <SoundBank v-else-if="activeTab === 'soundbank'" @select-tab="handleSelectTab" />
            <AdsrEnvelope v-else-if="activeTab === 'adsr'" />
            <TextMacro v-else-if="activeTab === 'macro'" />
            <LiveEditor v-else-if="activeTab === 'editor'" />
          </div>
        </div>

        <!-- Main Visualizer Panel -->
        <div class="lg:col-span-3 flex flex-col gap-6">
          <StepSequencer @select-tab="handleSelectTab" />
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, onUnmounted, ref, computed } from 'vue'
import { setupSse, closeSse, store } from './store'
import MasterSettings from './components/MasterSettings.vue'
import AdsrEnvelope from './components/AdsrEnvelope.vue'
import SoundBank from './components/SoundBank.vue'
import TextMacro from './components/TextMacro.vue'
import StepSequencer from './components/StepSequencer.vue'
import LiveEditor from './components/LiveEditor.vue'

const connectionStatus = computed(() => store.state.connectionStatus)

type TabId = 'master' | 'soundbank' | 'adsr' | 'macro' | 'editor'

const activeTab = ref<TabId>('master')

const tabs = [
  { id: 'master' as TabId, name: 'Master Settings' },
  { id: 'soundbank' as TabId, name: 'Sound Bank' },
  { id: 'adsr' as TabId, name: 'ADSR Envelope' },
  { id: 'macro' as TabId, name: 'Text-to-Sound Macro' },
  { id: 'editor' as TabId, name: 'Live Editor' }
]

function handleSelectTab(tabId: string) {
  if (tabId === 'editor') {
    activeTab.value = 'editor'
  }
}

onMounted(() => {
  setupSse()
})

onUnmounted(() => {
  closeSse()
})
</script>

<style scoped>
</style>
