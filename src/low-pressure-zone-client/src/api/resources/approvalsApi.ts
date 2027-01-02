import { sendGet, sendPost } from '../fetchFunctions.ts'

export default {
  get: (view: ApprovalView) => sendGet<ApprovalResponse[]>('/approvals', { view }),
  approve: (id: string) => sendPost(`/approvals/${id}/approve`),
  reject: (id: string) => sendPost(`/approvals/${id}/reject`),
  getPreviewUrl: (id: string) => `${import.meta.env.VITE_API_URL}/approvals/${id}/preview`
}

export type ApprovalView = 'pending' | 'history'
export type ApprovalStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled'

export interface ApprovalResponse {
  id: string
  type: string
  status: ApprovalStatus
  subjectName: string | null
  submittedAt: string | null
  resolvedAt: string | null
  resolvedByName: string | null
  canPreview: boolean
}
