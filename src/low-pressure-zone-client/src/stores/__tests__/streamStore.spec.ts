import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { StreamStatusResponse } from '@/api/resources/streamApi.ts'
import { useStreamStore } from '@/stores/streamStore.ts'

const refreshMock = vi.hoisted(() => ({
  callback: undefined as ((data: unknown) => void) | undefined
}))

vi.mock('@/composables/useRefresh.ts', () => ({
  useRefresh: (_api: unknown, callback: (data: unknown) => void) => {
    refreshMock.callback = callback
    return { isAutoRefreshing: false }
  }
}))

const liveStatus = (overrides: Partial<StreamStatusResponse> = {}): StreamStatusResponse => ({
  isOnline: true,
  isLive: true,
  isStatusStale: false,
  hasCustomBackground: true,
  backgroundVersion: 'v1',
  name: 'Test Stream',
  type: 'live',
  listenerCount: 1,
  startedAt: null,
  durationSeconds: null,
  mounts: [],
  ...overrides
})

describe('useStreamStore', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    localStorage.clear()
    refreshMock.callback = undefined
    vi.stubGlobal('fetch', vi.fn())
    Object.defineProperty(URL, 'createObjectURL', {
      configurable: true,
      value: vi.fn(() => 'blob:background')
    })
    Object.defineProperty(URL, 'revokeObjectURL', {
      configurable: true,
      value: vi.fn()
    })
  })

  it('loads a custom background for a live stream', async () => {
    const fetchMock = vi.mocked(fetch)
    fetchMock.mockResolvedValue({
      ok: true,
      blob: vi.fn().mockResolvedValue(new Blob(['image']))
    } as unknown as Response)
    const store = useStreamStore()

    refreshMock.callback?.(liveStatus())

    await vi.waitFor(() => {
      expect(store.customBackgroundUrl).toBe('blob:background')
    })
    expect(fetchMock).toHaveBeenCalledWith('http://localhost/stream/background', { credentials: 'include' })
  })

  it('deduplicates identical status updates after loading successfully', async () => {
    const fetchMock = vi.mocked(fetch)
    fetchMock.mockResolvedValue({
      ok: true,
      blob: vi.fn().mockResolvedValue(new Blob(['image']))
    } as unknown as Response)
    const store = useStreamStore()
    const status = liveStatus()

    refreshMock.callback?.(status)
    await vi.waitFor(() => expect(store.customBackgroundUrl).toBe('blob:background'))

    refreshMock.callback?.({ ...status })

    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('retries an identical status update after a failed background fetch', async () => {
    const fetchMock = vi.mocked(fetch)
    fetchMock
      .mockRejectedValueOnce(new Error('network failure'))
      .mockResolvedValueOnce({
        ok: true,
        blob: vi.fn().mockResolvedValue(new Blob(['image']))
      } as unknown as Response)
    vi.spyOn(console, 'error').mockImplementation(() => undefined)
    const store = useStreamStore()
    const status = liveStatus()

    refreshMock.callback?.(status)
    await vi.waitFor(() => expect(console.error).toHaveBeenCalled())

    refreshMock.callback?.({ ...status })

    await vi.waitFor(() => {
      expect(store.customBackgroundUrl).toBe('blob:background')
    })
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('clears and revokes the background when the stream goes offline', async () => {
    const fetchMock = vi.mocked(fetch)
    fetchMock.mockResolvedValue({
      ok: true,
      blob: vi.fn().mockResolvedValue(new Blob(['image']))
    } as unknown as Response)
    const store = useStreamStore()

    refreshMock.callback?.(liveStatus())
    await vi.waitFor(() => expect(store.customBackgroundUrl).toBe('blob:background'))

    refreshMock.callback?.(liveStatus({ isLive: false, hasCustomBackground: false }))

    expect(store.customBackgroundUrl).toBeNull()
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:background')
  })
})
