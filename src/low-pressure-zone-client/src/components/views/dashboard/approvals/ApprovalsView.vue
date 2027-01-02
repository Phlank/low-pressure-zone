<template>
  <Button
    ref="refreshButton"
    label="Refresh"
    :disabled="isLoading || isBusy"
    @click="refresh" />
  <Tabs v-model:value="view">
    <TabList>
      <Tab value="pending">Pending</Tab>
      <Tab value="history">History</Tab>
    </TabList>
    <TabPanels>
      <TabPanel :value="view">
        <Message
          v-if="loadFailed"
          severity="error">
          Approvals could not be loaded. Use Refresh to try again.
        </Message>
        <ApprovalsGrid
          v-else
          :approvals="approvals"
          :view="view"
          :is-loading="isLoading"
          :is-busy="isBusy"
          @preview="showPreview"
          @approve="resolveApproval($event, 'approve')"
          @deny="resolveApproval($event, 'reject')" />
      </TabPanel>
    </TabPanels>
  </Tabs>
  <Dialog
    :visible="preview !== null"
    header="Approval preview"
    :breakpoints="{ '9999px': '80vw', '640px': '95vw' }"
    :draggable="false"
    modal
    block-scroll
    maximizable
    @after-hide="restoreFocus"
    @update:visible="preview = null">
    <Message
      v-if="previewFailed"
      severity="error">
      Preview could not be loaded. The approval may have changed; close this dialog and refresh.
    </Message>
    <Image
      v-else-if="preview"
      :key="preview.id"
      :src="approvalsApi.getPreviewUrl(preview.id)"
      :alt="`Pending ${typeLabel(preview.type)} for ${subjectLabel(preview)}`"
      width="100%"
      crossorigin="use-credentials"
      @error="previewFailed = true" />
  </Dialog>
</template>

<script lang="ts" setup>
import {
  Button,
  Dialog,
  Divider,
  Drawer,
  Image,
  Message,
  Tab,
  TabList,
  TabPanel,
  TabPanels,
  Tabs,
  useToast
} from 'openvue'
import { computed, inject, ref, watch, type ComponentPublicInstance } from 'vue'
import approvalsApi, {
  type ApprovalResponse,
  type ApprovalView
} from '@/api/resources/approvalsApi.ts'
import tryHandleUnsuccessfulResponse from '@/api/tryHandleUnsuccessfulResponse.ts'
import { showSuccessToast } from '@/utils/toastUtils.ts'
import { parseDate } from '@/utils/dateUtils.ts'
import ApprovalsGrid from './ApprovalsGrid.vue'

const isMobile = inject('isMobile', ref(false))
const toast = useToast()
const view = ref<ApprovalView>('pending')
const approvals = ref<ApprovalResponse[]>([])
const isLoading = ref(false)
const loadFailed = ref(false)
const isBusy = ref(false)
const selected = ref<ApprovalResponse | null>(null)
const preview = ref<ApprovalResponse | null>(null)
const previewFailed = ref(false)
const refreshButton = ref<ComponentPublicInstance | null>(null)
let actionTrigger: HTMLElement | null = null
let refreshVersion = 0

const emptyMessage = computed(() =>
  view.value === 'pending' ? 'No approvals are pending.' : 'No approval history to display.'
)
const typeLabel = (type: string) => (type === 'StreamerBackground' ? 'Streamer background' : type)
const subjectLabel = (approval: ApprovalResponse) => approval.subjectName ?? 'Unknown subject'

const refresh = async () => {
  const version = ++refreshVersion
  isLoading.value = true
  loadFailed.value = false
  const response = await approvalsApi.get(view.value)
  if (version !== refreshVersion) return
  isLoading.value = false
  if (tryHandleUnsuccessfulResponse(response, toast)) {
    loadFailed.value = true
    return
  }
  approvals.value = response.data()
  if (preview.value && !approvals.value.some((approval) => approval.id === preview.value?.id)) {
    preview.value = null
  }
  selected.value = null
}

const openActions = (approval: ApprovalResponse, event: MouseEvent) => {
  actionTrigger = event.currentTarget as HTMLElement
  selected.value = approval
}

const restoreFocus = () => {
  if (selected.value || preview.value) return
  if (actionTrigger?.isConnected) actionTrigger.focus()
  else refreshButton.value?.$el.focus()
}

const showPreview = (approval: ApprovalResponse, event: MouseEvent) => {
  if (isBusy.value || isLoading.value || !approval.canPreview) return
  if (!selected.value) actionTrigger = event.currentTarget as HTMLElement
  selected.value = null
  previewFailed.value = false
  preview.value = approval
}

const resolveApproval = async (approval: ApprovalResponse, action: 'approve' | 'reject') => {
  if (isBusy.value || isLoading.value || approval.status !== 'Pending') return
  isBusy.value = true
  try {
    const response = await approvalsApi[action](approval.id)
    if (tryHandleUnsuccessfulResponse(response, toast)) {
      if (response.status === 404 || response.status === 409) await refresh()
      return
    }
    selected.value = null
    preview.value = null
    showSuccessToast(toast, 'Updated', `approval ${action === 'approve' ? 'approved' : 'rejected'}`)
    await refresh()
  } finally {
    isBusy.value = false
  }
}

watch(
  view,
  () => {
    selected.value = null
    preview.value = null
    approvals.value = []
    void refresh()
  },
  { immediate: true }
)
</script>
