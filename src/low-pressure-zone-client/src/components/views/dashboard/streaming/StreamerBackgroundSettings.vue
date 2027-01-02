<template>
  <section class="streamer-background-settings">
    <h2>Custom stream background</h2>
    <p>
      Upload a JPEG, PNG, or WebP image no larger than 10 MB, with each side between 1K and 4K
      pixels.
    </p>
    <input
      type="file"
      accept="image/jpeg,image/png,image/webp"
      :disabled="isBusy"
      @change="selectFile" />
    <Button
      label="Submit for approval"
      :disabled="!selectedFile || isBusy || status.hasPendingBackground"
      @click="upload" />
    <p v-if="status.hasApprovedBackground">An approved image is active for your stream.</p>
    <p v-if="status.hasPendingBackground">
      An image is awaiting approval. Your current approved image remains active until the
      replacement is approved.
    </p>
    <Button
      v-if="status.hasPendingBackground"
      label="Cancel pending image"
      severity="secondary"
      :disabled="isBusy"
      @click="cancelPending" />
    <Button
      v-if="status.hasApprovedBackground || status.hasPendingBackground"
      label="Remove background images"
      severity="danger"
      :disabled="isBusy"
      @click="remove" />
  </section>
</template>

<script lang="ts" setup>
import { Button, useToast } from 'openvue'
import { onMounted, ref } from 'vue'
import usersApi, { type StreamerBackgroundStatusResponse } from '@/api/resources/usersApi.ts'
import tryHandleUnsuccessfulResponse from '@/api/tryHandleUnsuccessfulResponse.ts'
import { showErrorToast, showSuccessToast } from '@/utils/toastUtils.ts'

const toast = useToast()
const selectedFile = ref<File | null>(null)
const isBusy = ref(false)
const status = ref<StreamerBackgroundStatusResponse>({
  hasApprovedBackground: false,
  hasPendingBackground: false
})

const refreshStatus = async () => {
  const response = await usersApi.getStreamerBackgroundStatus()
  if (tryHandleUnsuccessfulResponse(response, toast)) return
  status.value = response.data()
}

const selectFile = async (event: Event) => {
  const input = event.target as HTMLInputElement
  selectedFile.value = input.files?.[0] ?? null
  if (!selectedFile.value) return
  const file = selectedFile.value
  if (
    !['image/jpeg', 'image/png', 'image/webp'].includes(file.type) ||
    file.size > 10 * 1024 * 1024
  ) {
    selectedFile.value = null
    showErrorToast(toast, 'Choose a JPEG, PNG, or WebP image no larger than 10 MB.')
    return
  }
  try {
    const image = await createImageBitmap(file)
    const hasValidDimensions =
      image.width >= 1024 && image.height >= 1024 && image.width <= 4096 && image.height <= 4096
    image.close()
    if (!hasValidDimensions) {
      selectedFile.value = null
      showErrorToast(toast, 'Image dimensions must be between 1024 and 4096 pixels per side.')
    }
  } catch {
    selectedFile.value = null
    showErrorToast(toast, 'The selected file could not be read as an image.')
  }
}

const upload = async () => {
  if (!selectedFile.value) return
  isBusy.value = true
  try {
    const response = await usersApi.uploadStreamerBackground(selectedFile.value)
    if (tryHandleUnsuccessfulResponse(response, toast)) return
    selectedFile.value = null
    showSuccessToast(toast, 'Updated', 'background image submitted for approval')
    await refreshStatus()
  } finally {
    isBusy.value = false
  }
}

const remove = async () => {
  isBusy.value = true
  try {
    const response = await usersApi.deleteStreamerBackground()
    if (tryHandleUnsuccessfulResponse(response, toast)) return
    status.value = { hasApprovedBackground: false, hasPendingBackground: false }
    showSuccessToast(toast, 'Deleted', 'background images')
  } finally {
    isBusy.value = false
  }
}

const cancelPending = async () => {
  isBusy.value = true
  try {
    const response = await usersApi.deleteStreamerPendingBackground()
    if (tryHandleUnsuccessfulResponse(response, toast)) return
    showSuccessToast(toast, 'Deleted', 'pending background image')
    await refreshStatus()
  } finally {
    isBusy.value = false
  }
}

onMounted(refreshStatus)
</script>
