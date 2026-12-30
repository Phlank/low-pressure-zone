import { sendGet } from '@/api/fetchFunctions.ts'

const route = '/stream'

export default {
  getStatus: () => sendGet<StreamStatusResponse>(`${route}/status`),
  getConnectionInformation: () =>
    sendGet<ConnectionInformationResponse[]>(`${route}/connectioninfo`)
}

export interface StreamStatusResponse {
  isOnline: boolean
  isLive: boolean
  isStatusStale: boolean
  hasCustomBackground: boolean
  backgroundVersion: string | null
  name: string | null
  type: string | null
  listenerCount: number
  startedAt: string | null
  durationSeconds: number | null
  mounts: Mount[]
}

export interface Mount {
  name: string
  url: string
}

export const defaultStreamStatus: StreamStatusResponse = {
  isOnline: false,
  isLive: false,
  isStatusStale: false,
  hasCustomBackground: false,
  backgroundVersion: null,
  name: null,
  type: null,
  listenerCount: 0,
  startedAt: null,
  durationSeconds: null,
  mounts: [],
}

export interface ConnectionInformationResponse {
  streamType: string
  host: string
  port: string
  mount: string
  username: string
  password: string
  type: string
  displayName: string
}
