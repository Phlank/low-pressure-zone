import { computed, ref, watch } from 'vue'
import { defineStore } from 'pinia'
import streamApi, {
  defaultStreamStatus,
  type Mount,
  type StreamStatusResponse
} from '@/api/resources/streamApi.ts'
import { useRefresh } from '@/composables/useRefresh.ts'
import areObjectPropertiesEqual from '@/utils/areObjectPropertiesEqual.ts'
import { useLocalStorage } from '@vueuse/core'

const API_URL = import.meta.env.VITE_API_URL

export const useStreamStore = defineStore('streamStore', () => {
  const status = ref<StreamStatusResponse>(defaultStreamStatus)
  const getStatus = computed(() => status.value)
  const customBackgroundUrl = ref<string | null>(null)
  const mounts = computed(() =>
    status.value ? status.value.mounts.sort((a, b) => a.name.localeCompare(b.name)) : []
  )
  const selectedMountName = useLocalStorage<string | undefined>('selectedMount', undefined)
  const selectedMountUrl = computed(() => mounts.value.find(mount => selectedMountName.value === mount.name)?.url)

  const { isAutoRefreshing } = useRefresh(streamApi.getStatus, (data) => updateStatus(data), {
    autoRefreshInterval: 5000
  })

  let lastBackgroundName: string | null = null
  let lastBackgroundVersion: string | null = null
  let backgroundRequestId = 0
  const refreshCustomBackground = async (newStatus: StreamStatusResponse) => {
    if (!newStatus.hasCustomBackground || !newStatus.isLive) {
      backgroundRequestId++
      lastBackgroundName = null
      lastBackgroundVersion = null
      if (customBackgroundUrl.value) URL.revokeObjectURL(customBackgroundUrl.value)
      customBackgroundUrl.value = null
      return
    }
    if (
      lastBackgroundName === newStatus.name &&
      lastBackgroundVersion === newStatus.backgroundVersion &&
      customBackgroundUrl.value
    ) return
    lastBackgroundName = newStatus.name
    lastBackgroundVersion = newStatus.backgroundVersion
    const requestId = ++backgroundRequestId
    try {
      const response = await fetch(`${API_URL}/stream/background`, { credentials: 'include' })
      if (!response.ok) throw new Error(`Background image request failed with status ${response.status}`)
      const image = await response.blob()
      if (requestId !== backgroundRequestId) return
      if (customBackgroundUrl.value) URL.revokeObjectURL(customBackgroundUrl.value)
      customBackgroundUrl.value = URL.createObjectURL(image)
    } catch (error: unknown) {
      if (requestId === backgroundRequestId) {
        if (customBackgroundUrl.value) URL.revokeObjectURL(customBackgroundUrl.value)
        customBackgroundUrl.value = null
        lastBackgroundName = null
        lastBackgroundVersion = null
        console.error('Failed to load the custom stream background.', error)
      }
    }
  }

  const updateStatus = (newStatus: StreamStatusResponse) => {
    if (!areObjectPropertiesEqual(status.value, newStatus)) {
      status.value = newStatus
    }
    void refreshCustomBackground(newStatus)
    if (selectedMountName.value === undefined) {
      selectedMountName.value = newStatus.mounts.find((mount) => mount.name === '320')?.name
    }
  }

  let isTitleUpdatingStarted = false
  const startTitleUpdating = () => {
    if (isTitleUpdatingStarted) return

    isTitleUpdatingStarted = true
    updateSiteTitle(getStatus.value)
  }

  watch(getStatus, (newStatus) => {
    updateSiteTitle(newStatus)
  })

  const updateSiteTitle = (newStatus: StreamStatusResponse) => {
    if (!isTitleUpdatingStarted) return

    const nameText = newStatus.name ?? 'Unknown'
    const liveText = newStatus.isLive ? 'Live' : 'Offline'
    document.title = `${nameText} - ${liveText} - Low Pressure Zone`
  }

  const stopTitleUpdating = () => {
    isTitleUpdatingStarted = false
    document.title = 'Low Pressure Zone'
  }

  const selectMount = (mount: Mount | undefined) => {
    if (mount) selectedMountName.value = mount.name
  }

  return {
    status: getStatus,
    mounts,
    customBackgroundUrl,
    selectedMountName,
    selectedMountUrl,
    selectMount,
    isAutoRefreshing,
    startTitleUpdating,
    stopTitleUpdating
  }
})
