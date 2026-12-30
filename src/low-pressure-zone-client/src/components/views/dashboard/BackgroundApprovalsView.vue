<template>
  <section class="background-approvals">
    <h2>Pending stream backgrounds</h2>
    <p v-if="pending.length === 0">No background images are awaiting approval.</p>
    <article
      v-for="background in pending"
      :key="background.streamerId"
      class="background-approvals__item">
      <img
        :src="usersApi.getPendingStreamerBackgroundUrl(background.streamerId)"
        :alt="`Pending background for ${background.displayName ?? 'Unknown streamer'}`"
        crossorigin="use-credentials" />
      <p>Streamer: {{ background.displayName ?? 'Unknown streamer' }}</p>
      <div class="background-approvals__actions">
        <Button
          label="Approve"
          :disabled="isBusy"
          @click="approve(background.streamerId)" />
        <Button
          label="Reject"
          severity="danger"
          :disabled="isBusy"
          @click="reject(background.streamerId)" />
      </div>
    </article>
  </section>
</template>

<script lang="ts" setup>
import { Button, useToast } from 'openvue'
import { onMounted, ref } from 'vue'
import usersApi, { type StreamerBackgroundApprovalResponse } from '@/api/resources/usersApi.ts'
import tryHandleUnsuccessfulResponse from '@/api/tryHandleUnsuccessfulResponse.ts'
import { showSuccessToast } from '@/utils/toastUtils.ts'

const toast = useToast()
const pending = ref<StreamerBackgroundApprovalResponse[]>([])
const isBusy = ref(false)

const refresh = async () => {
  const response = await usersApi.getPendingStreamerBackgrounds()
  if (tryHandleUnsuccessfulResponse(response, toast)) return
  pending.value = response.data()
}

const approve = async (streamerId: number) => {
  isBusy.value = true
  try {
    const response = await usersApi.approveStreamerBackground(streamerId)
    if (tryHandleUnsuccessfulResponse(response, toast)) return
    showSuccessToast(toast, 'Updated', 'streamer background approved')
    await refresh()
  } finally {
    isBusy.value = false
  }
}

const reject = async (streamerId: number) => {
  isBusy.value = true
  try {
    const response = await usersApi.rejectStreamerBackground(streamerId)
    if (tryHandleUnsuccessfulResponse(response, toast)) return
    showSuccessToast(toast, 'Deleted', 'pending streamer background')
    await refresh()
  } finally {
    isBusy.value = false
  }
}

onMounted(refresh)
</script>

<style lang="scss">
.background-approvals {
  &__item {
    display: flex;
    flex-direction: column;
    gap: 1rem;
    padding: 1rem 0;
  }

  &__item img {
    max-width: min(100%, 800px);
    max-height: 450px;
    object-fit: contain;
  }

  &__actions {
    display: flex;
    gap: 1rem;
  }
}
</style>
