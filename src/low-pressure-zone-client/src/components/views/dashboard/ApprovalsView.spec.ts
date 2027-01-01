import { PrimeVue } from '@openvue/core'
import { ToastService } from 'openvue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApp, ref, type App } from 'vue'
import { ApiResponse } from '@/api/apiResponse.ts'
import type { ApprovalResponse, ApprovalView } from '@/api/resources/approvalsApi.ts'
import ApprovalsView from './ApprovalsView.vue'

const api = vi.hoisted(() => ({
  get: vi.fn(),
  approve: vi.fn(),
  reject: vi.fn(),
  getPreviewUrl: (id: string) => `http://localhost/approvals/${id}/preview`
}))
vi.mock('@/api/resources/approvalsApi.ts', () => ({ default: api }))

const pending: ApprovalResponse = {
  id: 'pending-id',
  type: 'StreamerBackground',
  status: 'Pending',
  subjectName: 'Test streamer',
  submittedAt: '2026-12-30T12:00:00Z',
  resolvedAt: null,
  resolvedByName: null,
  canPreview: true
}
const history: ApprovalResponse = {
  ...pending,
  status: 'Approved',
  resolvedAt: '2026-12-30T13:00:00Z',
  resolvedByName: 'Reviewer',
  canPreview: false
}
const listResponse = (items: ApprovalResponse[]) =>
  new ApiResponse<void, ApprovalResponse[]>({ status: 200, data: items })
const decisionResponse = () => new ApiResponse({ status: 204 })
let app: App | undefined

const mount = (mobile = false) => {
  const container = document.createElement('div')
  document.body.appendChild(container)
  app = createApp(ApprovalsView)
  app.use(PrimeVue)
  app.use(ToastService)
  app.provide('isMobile', ref(mobile))
  app.mount(container)
}
const button = (label: string) => {
  const result = [...document.querySelectorAll('button')].find(
    (element) =>
      element.textContent?.trim() === label || element.getAttribute('aria-label') === label
  )
  if (!result) throw new Error(`Button not found: ${label}`)
  return result
}
const tab = (label: string) => {
  const result = [...document.querySelectorAll<HTMLElement>('[role="tab"]')].find(
    (element) => element.textContent?.trim() === label
  )
  if (!result) throw new Error(`Tab not found: ${label}`)
  return result
}

describe('ApprovalsView', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe() {}
        unobserve() {}
        disconnect() {}
      }
    )
    api.get
      .mockReset()
      .mockImplementation((view: ApprovalView) =>
        Promise.resolve(listResponse(view === 'pending' ? [pending] : [history]))
      )
    api.approve.mockReset().mockResolvedValue(decisionResponse())
    api.reject.mockReset().mockResolvedValue(decisionResponse())
  })
  afterEach(() => {
    app?.unmount()
    app = undefined
    document.body.replaceChildren()
  })

  it('uses a desktop table and switches to read-only history', async () => {
    mount()
    await vi.waitFor(() =>
      expect(document.querySelector('table')?.textContent).toContain('Test streamer')
    )
    expect(button('Approve')).toBeDefined()
    expect(button('Preview')).toBeDefined()
    expect(button('Deny')).toBeDefined()
    tab('History').click()
    await vi.waitFor(() =>
      expect(document.querySelector('table')?.textContent).toContain('Reviewer')
    )
    expect(api.get).toHaveBeenLastCalledWith('history')
    expect(document.querySelector('table')?.textContent).toContain('Approved')
    expect(
      [...document.querySelectorAll('button')].some((element) =>
        ['Preview', 'Approve', 'Deny'].includes(element.getAttribute('aria-label') ?? '')
      )
    ).toBe(false)
  })

  it('only offers desktop preview when available and opens the selected preview', async () => {
    api.get.mockResolvedValue(
      listResponse([pending, { ...pending, id: 'no-preview', canPreview: false }])
    )
    mount()
    await vi.waitFor(() =>
      expect(document.querySelectorAll('button[aria-label="Approve"]')).toHaveLength(2)
    )
    expect(document.querySelectorAll('button[aria-label="Preview"]')).toHaveLength(1)
    const previewButton = button('Preview')
    previewButton.click()
    await vi.waitFor(() =>
      expect(document.querySelector('img')?.getAttribute('src')).toBe(
        'http://localhost/approvals/pending-id/preview'
      )
    )
  })

  it('uses mobile cards and a named action drawer with a credentialed preview', async () => {
    mount(true)
    await vi.waitFor(() => expect(document.body.textContent).toContain('Test streamer'))
    expect(document.querySelector('table')).toBeNull()
    expect(button('Actions').getAttribute('aria-label')).toBe('Actions for Test streamer')
    button('Actions').click()
    await vi.waitFor(() => expect(button('Preview')).toBeDefined())
    button('Preview').click()
    await vi.waitFor(() =>
      expect(document.querySelector('img')?.getAttribute('src')).toBe(
        'http://localhost/approvals/pending-id/preview'
      )
    )
    expect(document.querySelector('img')?.getAttribute('crossorigin')).toBe('use-credentials')
    expect(document.querySelector('img')?.getAttribute('alt')).toContain('Test streamer')
    document.querySelector('img')?.dispatchEvent(new Event('error'))
    await vi.waitFor(() =>
      expect(document.body.textContent).toContain('Preview could not be loaded')
    )
  })

  it.each(['approve', 'reject'] as const)(
    'prevents duplicate %s requests and refreshes the queue',
    async (action) => {
      let finish!: (response: ReturnType<typeof decisionResponse>) => void
      api[action].mockImplementation(
        () =>
          new Promise((resolve) => {
            finish = resolve
          })
      )
      mount()
      await vi.waitFor(() =>
        expect(document.querySelector('table')?.textContent).toContain('Test streamer')
      )
      const label = action === 'approve' ? 'Approve' : 'Deny'
      button(label).click()
      await vi.waitFor(() => expect(button(label).disabled).toBe(true))
      button(label).click()
      expect(api[action]).toHaveBeenCalledTimes(1)
      expect(api[action]).toHaveBeenCalledWith('pending-id')
      api.get.mockResolvedValue(listResponse([]))
      finish(decisionResponse())
      await vi.waitFor(() =>
        expect(document.body.textContent).toContain('No approvals are pending.')
      )
      expect(api.get).toHaveBeenCalledTimes(2)
      expect(button('Refresh').disabled).toBe(false)
    }
  )

  it('distinguishes load failure from an empty queue and allows retry', async () => {
    api.get.mockResolvedValueOnce(new ApiResponse({ status: 500 }))
    mount()
    await vi.waitFor(() =>
      expect(document.body.textContent).toContain('Approvals could not be loaded')
    )
    expect(document.body.textContent).not.toContain('No approvals are pending.')
    button('Refresh').click()
    await vi.waitFor(() =>
      expect(document.querySelector('table')?.textContent).toContain('Test streamer')
    )
  })

  it('ignores an old pending response after switching to history', async () => {
    let finish!: (response: ReturnType<typeof listResponse>) => void
    api.get.mockImplementation((view: ApprovalView) =>
      view === 'pending'
        ? new Promise((resolve) => {
            finish = resolve
          })
        : Promise.resolve(listResponse([history]))
    )
    mount()
    tab('History').click()
    await vi.waitFor(() =>
      expect(document.querySelector('table')?.textContent).toContain('Reviewer')
    )
    finish(listResponse([{ ...pending, subjectName: 'Stale streamer' }]))
    await Promise.resolve()
    expect(document.body.textContent).not.toContain('Stale streamer')
  })

  it('refreshes a stale approval after a conflict without claiming success', async () => {
    api.approve.mockResolvedValue(new ApiResponse({ status: 409 }))
    mount()
    await vi.waitFor(() =>
      expect(document.querySelector('table')?.textContent).toContain('Test streamer')
    )
    api.get.mockResolvedValue(listResponse([]))
    button('Approve').click()
    await vi.waitFor(() => expect(document.body.textContent).toContain('No approvals are pending.'))
    expect(api.approve).toHaveBeenCalledTimes(1)
  })
})
