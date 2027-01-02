import { afterEach, describe, expect, it, vi } from 'vitest'
import { createApp, h, nextTick, ref, type App } from 'vue'
import StreamBackground from './StreamBackground.vue'

let app: App | undefined

afterEach(() => {
  app?.unmount()
  app = undefined
  document.body.replaceChildren()
  vi.unstubAllGlobals()
})

describe('StreamBackground', () => {
  it('retains the old image until it leaves and releases remaining images on unmount', async () => {
    const createObjectURL = vi
      .fn()
      .mockReturnValueOnce('blob:first')
      .mockReturnValueOnce('blob:second')
    const revokeObjectURL = vi.fn()
    vi.stubGlobal('URL', { createObjectURL, revokeObjectURL })
    const image = ref<Blob | null>(null)
    const container = document.createElement('div')
    document.body.appendChild(container)
    app = createApp({ render: () => h(StreamBackground, { image: image.value }) })
    app.mount(container)

    image.value = new Blob(['first'])
    await nextTick()
    expect(container.querySelector('[data-url="blob:first"]')).not.toBeNull()
    image.value = new Blob(['second'])
    await nextTick()
    expect(container.querySelector('[data-url="blob:first"]')).not.toBeNull()
    expect(container.querySelector('[data-url="blob:second"]')).not.toBeNull()
    expect(revokeObjectURL).not.toHaveBeenCalled()
    await vi.waitFor(() => expect(revokeObjectURL).toHaveBeenCalledWith('blob:first'))

    app.unmount()
    app = undefined
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:second')
  })

  it('fades out the image when the stream goes offline', async () => {
    const revokeObjectURL = vi.fn()
    vi.stubGlobal('URL', { createObjectURL: vi.fn(() => 'blob:background'), revokeObjectURL })
    const image = ref<Blob | null>(new Blob(['image']))
    const container = document.createElement('div')
    document.body.appendChild(container)
    app = createApp({ render: () => h(StreamBackground, { image: image.value }) })
    app.mount(container)

    image.value = null
    await nextTick()
    expect(container.querySelector('[data-url="blob:background"]')).not.toBeNull()
    await vi.waitFor(() => expect(revokeObjectURL).toHaveBeenCalledWith('blob:background'))
  })
})
