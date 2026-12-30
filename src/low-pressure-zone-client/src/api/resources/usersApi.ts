import { sendDelete, sendGet, sendPost, sendPut } from '../fetchFunctions.ts'

const route = (id?: string) => id ? `/users/${id}` : '/users'

export default {
  get: () => sendGet<UserResponse[]>(route()),
  createStreamer: (userId: string) => sendPost(`${route()}/streamers/link/${userId}`),
  createStreamers: () => sendPost(`${route()}/streamers/link`),
  putStreamer: (request: StreamerRequest) =>
    sendPut<StreamerRequest>(`${route()}/streamers`, request),
  getStreamerPassword: () => sendGet<StreamerPasswordResponse>(`${route()}/streamers/password`),
  putEnabled: (id: string, enabled: boolean) => sendPut(`${route(id)}/enabled`, { enabled: enabled }),
  getStreamerBackgroundStatus: () =>
    sendGet<StreamerBackgroundStatusResponse>('/users/streamers/background'),
  uploadStreamerBackground: (file: File) => {
    const form = new FormData()
    form.append('file', file)
    return sendPost<FormData>('/users/streamers/background', form)
  },
  deleteStreamerBackground: () => sendDelete('/users/streamers/background'),
  deleteStreamerPendingBackground: () => sendDelete('/users/streamers/background/pending'),
  getPendingStreamerBackgrounds: () =>
    sendGet<StreamerBackgroundApprovalResponse[]>('/users/streamers/background/pending'),
  approveStreamerBackground: (streamerId: number) =>
    sendPost(`/users/streamers/background/pending/${streamerId}/approve`),
  rejectStreamerBackground: (streamerId: number) =>
    sendDelete(`/users/streamers/background/pending/${streamerId}`),
  getPendingStreamerBackgroundUrl: (streamerId: number) =>
    `${import.meta.env.VITE_API_URL}/users/streamers/background/pending/${streamerId}`
}

export interface StreamerBackgroundStatusResponse {
  hasApprovedBackground: boolean
  hasPendingBackground: boolean
}

export interface StreamerBackgroundApprovalResponse {
  streamerId: number
  contentType: string
  displayName: string | null
}

export interface UserResponse {
  id: string
  displayName: string
  registrationDate: string
  isAdmin: boolean
  isStreamer: boolean
  canBeEnabled: boolean
  canBeDisabled: boolean
}

export interface StreamerRequest {
  displayName: string
}

export interface StreamerPasswordResponse {
  password: string
}
