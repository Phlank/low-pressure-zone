<template>
  <div class="grid-actions">
    <div class="grid-actions__buttons">
      <div
        v-if="!isCombinedIcon"
        class="grid-actions__buttons__multi">
        <div
          v-for="action in visibleActions"
          :key="action.name">
          <Button
            :disabled="props.disabled"
            :aria-label="action.name"
            :icon="action.icon"
            :severity="action.severity"
            class="grid-actions__buttons__item"
            outlined
            rounded
            @click="handleActionClick(action, $event)" />
        </div>
      </div>
      <Button
        v-else
        :disabled="props.disabled"
        :aria-label="mobileButtonAriaLabel"
        class="grid-actions__buttons__item"
        icon="pi pi-ellipsis-h"
        :label="mobileButtonText"
        outlined
        rounded
        severity="secondary"
        @click="handleCombinedClick" />
    </div>
    <GridActionsDrawer
      v-model:visible="showActionSelectDrawer"
      :visible-actions="visibleActions"
      @action-clicked="handleDrawerActionClick" />
  </div>
</template>

<script lang="ts" setup>
import { Button } from 'openvue'
import { computed, inject, ref, type Ref } from 'vue'
import { type GridAction, type GridActionEmits, gridActions } from './gridAction'
import GridActionsDrawer from './GridActionsDrawer.vue'

const isMobile: Ref<boolean> | undefined = inject('isMobile')

const props = withDefaults(
  defineProps<{
    mobileButtonText?: string
    mobileButtonAriaLabel?: string
    showCreate?: boolean
    showDownload?: boolean
    showArchive?: boolean
    showEdit?: boolean
    showClipboard?: boolean
    showDelete?: boolean
    showInfo?: boolean
    showResend?: boolean
    showDisconnect?: boolean
    showDisable?: boolean
    showEnable?: boolean
    showPreview?: boolean
    showApprove?: boolean
    showDeny?: boolean
    disabled?: boolean
  }>(),
  {
    showCreate: false,
    mobileButtonAriaLabel: 'Actions',
    showDownload: false,
    showArchive: false,
    showEdit: false,
    showClipboard: false,
    showDelete: false,
    showInfo: false,
    showResend: false,
    showDisconnect: false,
    showDisable: false,
    showEnable: false,
    showPreview: false,
    showApprove: false,
    showDeny: false,
    disabled: false
  }
)

const emit = defineEmits<GridActionEmits>()

const visibleActions = computed(() => {
  const actions: GridAction[] = []
  if (props.showCreate) actions.push(gridActions.create)
  if (props.showDownload) actions.push(gridActions.download)
  if (props.showArchive) actions.push(gridActions.archive)
  if (props.showEdit) actions.push(gridActions.edit)
  if (props.showClipboard) actions.push(gridActions.clipboard)
  if (props.showDelete) actions.push(gridActions.delete)
  if (props.showInfo) actions.push(gridActions.info)
  if (props.showResend) actions.push(gridActions.resend)
  if (props.showDisconnect) actions.push(gridActions.disconnect)
  if (props.showDisable) actions.push(gridActions.disable)
  if (props.showEnable) actions.push(gridActions.enable)
  if (props.showPreview) actions.push(gridActions.preview)
  if (props.showApprove) actions.push(gridActions.approve)
  if (props.showDeny) actions.push(gridActions.deny)
  return actions
})

const isCombinedIcon = computed(() => {
  return isMobile?.value && visibleActions.value.length >= 2
})

const showActionSelectDrawer = ref(false)
const handleCombinedClick = () => {
  showActionSelectDrawer.value = true
}

const handleActionClick = (action: GridAction, event: MouseEvent) => {
  if (action.emit === 'preview') emit('preview', event)
  else emit(action.emit as never)
}

const handleDrawerActionClick = (action: GridAction, event: MouseEvent) => {
  showActionSelectDrawer.value = false
  handleActionClick(action, event)
}
</script>

<style lang="scss">
@use '@/assets/styles/variables';

.grid-actions {
  &__buttons {
    width: 100px;
    min-width: max-content;
    min-height: 40px;
    text-align: center;

    &__multi {
      display: flex;
      flex-direction: row;
      justify-content: center;
    }

    @include variables.mobile {
      width: 40px;
      min-width: 0;
    }

    &__item {
      margin: 0 variables.$space-s;
      @include variables.mobile {
        margin: variables.$space-s 0;
      }
    }
  }
}
</style>
