<template>
  <DataTable
    v-if="!isMobile"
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
      class="grid-action-col grid-action-col--3"
      header="Actions">
      <template #body="{ data }: { data: ApprovalResponse }">
        <GridActions
          :show-preview="data.canPreview"
          :disabled="isBusy || isLoading"
          show-approve
          show-deny
          @preview="emit('preview', data, $event)"
          @approve="emit('approve', data)"
          @deny="emit('deny', data)" />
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
          <GridActions
            mobile-button-text="Actions"
            :mobile-button-aria-label="`Actions for ${subjectLabel(approval)}`"
            :show-preview="approval.canPreview"
            :disabled="isBusy || isLoading"
            show-approve
            show-deny
            @preview="emit('preview', approval, $event)"
            @approve="emit('approve', approval)"
            @deny="emit('deny', approval)" />
        </template>
      </Card>
    </template>
  </DataView>
</template>

<script lang="ts" setup>
import { Card, Column, DataTable, DataView, Message, ProgressSpinner, Tag } from 'openvue'
import { computed, inject, ref } from 'vue'
import type { ApprovalResponse, ApprovalView } from '@/api/resources/approvalsApi.ts'
import GridActions from '@/components/data/grid-actions/GridActions.vue'
import { mobilePaginatorTemplate } from '@/constants/componentTemplates.ts'
import { parseDate } from '@/utils/dateUtils.ts'

const props = defineProps<{
  approvals: ApprovalResponse[]
  view: ApprovalView
  isLoading: boolean
  isBusy: boolean
}>()

const emit = defineEmits<{
  preview: [approval: ApprovalResponse, event: MouseEvent]
  approve: [approval: ApprovalResponse]
  deny: [approval: ApprovalResponse]
}>()

const isMobile = inject('isMobile', ref(false))
const emptyMessage = computed(() =>
  props.view === 'pending' ? 'No approvals are pending.' : 'No approval history to display.'
)
const typeLabel = (type: string) => (type === 'StreamerBackground' ? 'Streamer background' : type)
const subjectLabel = (approval: ApprovalResponse) => approval.subjectName ?? 'Unknown subject'
const textParts = (value: string) => value.match(/.{1,8}/gsu) ?? []
const dateLabel = (date: string | null) => (date ? parseDate(date).toLocaleString() : 'Unknown')
</script>
