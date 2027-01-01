import { PrimeVue } from '@openvue/core'
import { describe, expect, it, vi } from 'vitest'
import { createApp, h, ref } from 'vue'
import GridActions from './GridActions.vue'

describe('GridActions', () => {
  it('emits the new actions from the mobile action drawer', async () => {
    const preview = vi.fn()
    const approve = vi.fn()
    const deny = vi.fn()
    const container = document.createElement('div')
    document.body.appendChild(container)
    const app = createApp({
      render: () =>
        h(GridActions, {
          showPreview: true,
          showApprove: true,
          showDeny: true,
          onPreview: preview,
          onApprove: approve,
          onDeny: deny
        })
    })
    app.use(PrimeVue)
    app.provide('isMobile', ref(true))
    app.mount(container)

    try {
      for (const [label, handler] of [
        ['Preview', preview],
        ['Approve', approve],
        ['Deny', deny]
      ] as const) {
        container.querySelector<HTMLButtonElement>('button[aria-label="Actions"]')?.click()
        await vi.waitFor(() => {
          const button = [...document.querySelectorAll('button')].find(
            (element) => element.textContent?.trim() === label
          )
          expect(button).toBeDefined()
          button?.click()
        })
        expect(handler).toHaveBeenCalledOnce()
        await vi.waitFor(() => expect(document.querySelector('.grid-actions-drawer')).toBeNull())
      }
    } finally {
      app.unmount()
      container.remove()
    }
  })
})
