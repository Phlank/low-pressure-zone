<template>
  <Tabs v-model:value="view">
    <TabList>
      <Tab value="pending">Pending</Tab>
      <Tab value="history">History</Tab>
    </TabList>
    <TabPanels>
      <TabPanel :value="view">
        <Toolbar>
          <template #start>
            <span>{{ view === 'pending' ? 'Pending approvals' : 'Approval history' }}</span>
          </template>
          <template #end>
            <Button
              ref="refreshButton"
              label="Refresh"
              icon="pi pi-refresh"
              :disabled="isBusy || isLoading"
              @click="refresh" />
          </template>
        </Toolbar>
        <Message
          v-if="loadFailed"
          severity="error">
          Approvals could not be loaded. Use Refresh to try again.
        </Message>
        <DataTable
          v-else-if="!isMobile"
          :key="view"
          :value="approvals"
          :loading="isLoading"
          :rows="10"
          data-key="id"
          paginator>
          <template #empty>{{ emptyMessage }}</template>
          <Column header="Type">
            <template #body="{ data }: { data: ApprovalResponse }">
              {{ typeLabel(data.type) }}
            </template>
          </Column>
          <Column header="Subject">
            <template #body="{ data }: { data: ApprovalResponse }">
              <span
                v-for="(part, index) in textParts(subjectLabel(data))"
                :key="index"
                >{{ part }}<wbr
              /></span>
            </template>
          </Column>
          <Column header="Submitted">
            <template #body="{ data }: { data: ApprovalResponse }">
              {{ dateLabel(data.submittedAt) }}
            </template>
          </Column>
          <Column
            v-if="view === 'history'"
            field="status"
            header="Status" />
          <Column
            v-if="view === 'history'"
            header="Resolved">
            <template #body="{ data }: { data: ApprovalResponse }">
              {{ dateLabel(data.resolvedAt) }}
            </template>
          </Column>
          <Column
            v-if="view === 'history'"
            header="Resolved by">
            <template #body="{ data }: { data: ApprovalResponse }">
              <span
                v-for="(part, index) in textParts(data.resolvedByName ?? 'Unknown')"
                :key="index"
                >{{ part }}<wbr
              /></span>
            </template>
          </Column>
          <Column
            v-if="view === 'pending'"
            header="Actions">
            <template #body="{ data }: { data: ApprovalResponse }">
              <ButtonGroup>
                <Button
                  v-if="data.canPreview"
                  label="Preview"
                  icon="pi pi-eye"
                  severity="secondary"
                  :disabled="isBusy || isLoading"
                  @click="showPreview(data, $event)" />
                <Button
                  label="Approve"
                  icon="pi pi-check"
                  severity="success"
                  :disabled="isBusy || isLoading"
                  @click="resolveApproval(data, 'approve')" />
                <Button
                  label="Reject"
                  icon="pi pi-times"
                  severity="danger"
                  :disabled="isBusy || isLoading"
                  @click="resolveApproval(data, 'reject')" />
              </ButtonGroup>
            </template>
          </Column>
        </DataTable>
        <ProgressSpinner
          v-else-if="isLoading"
          aria-label="Loading approvals" />
        <DataView
          v-else
          :key="view"
          :value="approvals"
          :rows="5"
          :paginator-template="mobilePaginatorTemplate"
          data-key="id"
          paginator>
          <template #empty>
            <Message severity="info">{{ emptyMessage }}</Message>
          </template>
          <template #list="{ items }: { items: ApprovalResponse[] }">
            <Card
              v-for="approval in items"
              :key="approval.id">
              <template #title>
                <span
                  v-for="(part, index) in textParts(subjectLabel(approval))"
                  :key="index"
                  >{{ part }}<wbr
                /></span>
              </template>
              <template #subtitle>{{ typeLabel(approval.type) }}</template>
              <template #content>
                <p>Submitted: {{ dateLabel(approval.submittedAt) }}</p>
                <template v-if="view === 'history'">
                  <Tag :value="approval.status" />
                  <p>Resolved: {{ dateLabel(approval.resolvedAt) }}</p>
                  <p>
                    Resolved by:
                    <span
                      v-for="(part, index) in textParts(approval.resolvedByName ?? 'Unknown')"
                      :key="index"
                      >{{ part }}<wbr
                    /></span>
                  </p>
                </template>
              </template>
              <template
                v-if="view === 'pending'"
                #footer>
                <Button
                  label="Actions"
                  icon="pi pi-ellipsis-h"
                  :aria-label="`Actions for ${subjectLabel(approval)}`"
                  :disabled="isBusy"
                  outlined
                  fluid
                  @click="openActions(approval, $event)" />
              </template>
            </Card>
          </template>
        </DataView>
      </TabPanel>
    </TabPanels>
  </Tabs>
  <Drawer
    :visible="selected !== null"
    header="Approval actions"
    position="bottom"
    block-scroll
    @after-hide="restoreFocus"
    @update:visible="selected = null">
    <template v-if="selected">
      <Button
        v-if="selected.canPreview"
        label="Preview"
        icon="pi pi-eye"
        severity="secondary"
        :disabled="isBusy || isLoading"
        fluid
        @click="showPreview(selected, $event)" />
      <Divider v-if="selected.canPreview" />
      <Button
        label="Approve"
        icon="pi pi-check"
        severity="success"
        :disabled="isBusy || isLoading"
        fluid
        @click="resolveApproval(selected, 'approve')" />
      <Divider />
      <Button
        label="Reject"
        icon="pi pi-times"
        severity="danger"
        :disabled="isBusy || isLoading"
        fluid
        @click="resolveApproval(selected, 'reject')" />
    </template>
  </Drawer>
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
  ButtonGroup,
  Card,
  Column,
  DataTable,
  DataView,
  Dialog,
  Divider,
  Drawer,
  Image,
  Message,
  ProgressSpinner,
  Tab,
  TabList,
  TabPanel,
  TabPanels,
  Tabs,
  Tag,
  Toolbar,
  useToast
} from 'openvue'
import { computed, inject, ref, watch, type ComponentPublicInstance } from 'vue'
import approvalsApi, {
  type ApprovalResponse,
  type ApprovalView
} from '@/api/resources/approvalsApi.ts'
import tryHandleUnsuccessfulResponse from '@/api/tryHandleUnsuccessfulResponse.ts'
import { mobilePaginatorTemplate } from '@/constants/componentTemplates.ts'
import { showSuccessToast } from '@/utils/toastUtils.ts'
import { parseDate } from '@/utils/dateUtils.ts'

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
const textParts = (value: string) => value.match(/.{1,8}/gsu) ?? []
const dateLabel = (date: string | null) => (date ? parseDate(date).toLocaleString() : 'Unknown')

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

const openActions = (approval: ApprovalResponse, event: Event) => {
  actionTrigger = event.currentTarget as HTMLElement
  selected.value = approval
}

const restoreFocus = () => {
  if (selected.value || preview.value) return
  if (actionTrigger?.isConnected) actionTrigger.focus()
  else refreshButton.value?.$el.focus()
}

const showPreview = (approval: ApprovalResponse, event: Event) => {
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
