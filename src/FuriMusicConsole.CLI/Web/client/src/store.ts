import { reactive, readonly } from 'vue'
import axios from 'axios'

export interface Adsr {
  attack: number
  decay: number
  sustain: number
  release: number
}

export interface SynthState {
  bpm: number
  volume: number
  oscillatorType: string
  adsr: Adsr
  steps: (string | null)[]
  currentStepIndex: number
  liveDsl: string
  validationErrors: string[]
  connectionStatus: 'connected' | 'connecting' | 'disconnected'
}

const state = reactive<SynthState>({
  bpm: 120,
  volume: 0.8,
  oscillatorType: 'sine',
  adsr: {
    attack: 0.1,
    decay: 0.2,
    sustain: 0.8,
    release: 0.3
  },
  steps: Array(16).fill(null),
  currentStepIndex: -1,
  liveDsl: '',
  validationErrors: [],
  connectionStatus: 'disconnected'
})

let eventSource: EventSource | null = null

export function setupSse() {
  if (eventSource) {
    eventSource.close()
  }
  state.connectionStatus = 'connecting'
  eventSource = new EventSource('/api/events')
  
  eventSource.onopen = () => {
    state.connectionStatus = 'connected'
  }
  
  eventSource.onerror = () => {
    state.connectionStatus = 'connecting'
  }

  eventSource.onmessage = (event) => {
    try {
      const data = JSON.parse(event.data)
      state.bpm = data.bpm
      state.volume = data.volume
      state.oscillatorType = data.oscillatorType
      state.adsr = data.adsr
      state.steps = data.steps
      state.currentStepIndex = data.currentStepIndex
    } catch (err) {
      console.error('Failed to parse SSE event data', err)
    }
  }
}

export function closeSse() {
  if (eventSource) {
    eventSource.close()
    eventSource = null
  }
  state.connectionStatus = 'disconnected'
}

export async function postState(payload: any) {
  try {
    await axios.post('/api/state', payload)
  } catch (err) {
    console.error('Failed to post state', err)
  }
}

export async function fetchLiveDsl() {
  try {
    const response = await axios.get('/api/live')
    state.liveDsl = response.data
    return response.data
  } catch (err) {
    console.error('Failed to fetch live DSL', err)
    return ''
  }
}

export async function saveLiveDsl(dslText: string) {
  try {
    state.validationErrors = []
    await axios.post('/api/live', dslText, {
      headers: {
        'Content-Type': 'text/plain'
      }
    })
    state.liveDsl = dslText
    return { success: true }
  } catch (err: any) {
    if (err.response && err.response.data && err.response.data.errors) {
      state.validationErrors = err.response.data.errors
    } else {
      state.validationErrors = [err.message]
    }
    return { success: false, errors: state.validationErrors }
  }
}

export const store = {
  state: readonly(state),
  setBpm(val: number) {
    state.bpm = val
    postState({ bpm: val })
  },
  setVolume(val: number) {
    state.volume = val
    postState({ volume: val })
  },
  setOscillatorType(val: string) {
    state.oscillatorType = val
    postState({ oscillatorType: val })
  },
  setAdsr(attack: number, decay: number, sustain: number, release: number) {
    state.adsr.attack = attack
    state.adsr.decay = decay
    state.adsr.sustain = sustain
    state.adsr.release = release
    postState({
      adsr: { attack, decay, sustain, release }
    })
  },
  toggleStep(stepIndex: number, note: string) {
    const current = state.steps[stepIndex]
    const next = current === note ? null : note
    state.steps[stepIndex] = next
    postState({ steps: state.steps })
  },
  generateMacro(text: string) {
    postState({ text })
  },
  clearPattern() {
    state.steps = Array(16).fill(null)
    postState({ clear: true })
  },
  updateLiveDslLocal(dsl: string) {
    state.liveDsl = dsl
  },
  clearValidationErrors() {
    state.validationErrors = []
  }
}
