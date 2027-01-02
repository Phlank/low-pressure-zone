<template>
  <div class="timeslot-form">
    <FormArea align-actions="right">
      <IftaFormField
        input-id="startInput"
        label="Start"
        size="xs">
        <InputText
          id="startInput"
          :model-value="formatReadableTime(parseDate(timeslotForm.state.value.startsAt))"
          disabled />
      </IftaFormField>
      <IftaFormField
        input-id="durationInput"
        label="Duration"
        size="xs">
        <Select
          id="durationInput"
          v-model:model-value="timeslotForm.state.value.duration"
          :disabled="isSubmitting"
          :options="durationOptions"
          option-label="label"
          option-value="value">
        </Select>
      </IftaFormField>
      <IftaFormField
        v-if="selectablePerformers.length > 0"
        :message="timeslotForm.val.message('performerId')"
        input-id="performerInput"
        label="Performer"
        size="m">
        <Select
          id="performerInput"
          v-model:model-value="timeslotForm.state.value.performerId"
          :disabled="isSubmitting || selectablePerformers.length === 1"
          :invalid="!timeslotForm.val.isValid('performerId')"
          :options="selectablePerformers"
          autofocus
          option-label="name"
          option-value="id"
          @change="() => timeslotForm.val.validateIfDirty('performerId')" />
      </IftaFormField>
      <IftaFormField
        v-if="selectablePerformers.length === 0"
        :message="performerForm.val.message('name')"
        input-id="performerNameInput"
        label="Performer Name"
        size="m">
        <InputText
          id="performerNameInput"
          v-model:model-value="performerForm.state.value.name"
          :disabled="isSubmitting"
          :invalid="!performerForm.val.isValid('name')"
          autofocus />
      </IftaFormField>
      <IftaFormField
        v-if="selectablePerformers.length === 0"
        :message="performerForm.val.message('socialUrl')"
        input-id="performerUrlInput"
        label="Performer URL"
        optional
        size="m">
        <InputText
          id="performerUrlInput"
          v-model:model-value="performerForm.state.value.socialUrl"
          :disabled="isSubmitting"
          :invalid="!performerForm.val.isValid('socialUrl')" />
      </IftaFormField>
      <IftaFormField
        :message="timeslotForm.val.message('subtitle')"
        input-id="subtitleInput"
        label="Subtitle"
        optional
        size="m">
        <InputText
          id="subtitleInput"
          v-model:model-value="timeslotForm.state.value.subtitle"
          :disabled="isSubmitting"
          :invalid="!timeslotForm.val.isValid('subtitle')" />
      </IftaFormField>
      <IftaFormField
        input-id="reminderInput"
        label="Email Reminder"
        optional
        size="m">
        <Select
          id="reminderInput"
          v-model:model-value="timeslotForm.state.value.reminderTime"
          :disabled="isSubmitting"
          :options="reminderOptions"
          option-label="label"
          option-value="value"
          @update:model-value="updateDefaultReminderTime">
          <template #value>
            <span v-if="timeslotForm.state.value.reminderTime === null">No Reminder</span>
            <span v-else>{{
              reminderOptions.find((opt) => opt.value === timeslotForm.state.value.reminderTime)
                ?.label
            }}</span>
          </template>
        </Select>
      </IftaFormField>
    </FormArea>
    <Divider />
    <FormArea v-if="existingSlot === undefined || existingSlot.isPrerecorded">
      <FormField
        :message="timeslotForm.val.message('file')"
        class="timeslot-form__file-upload"
        input-id="fileInput"
        label="Upload Mix"
        optional
        size="m">
        <div class="timeslot-form__file-upload__help-text">
          <div>File limits:</div>
          <ul>
            <li>No larger than 1 GB.</li>
            <li>
              Accepted encodings: wav, flac, m4a/mp4, ogg+opus, ogg+vorbis. All non-mp3 files are
              re-encoded to 320kbps mp3.
            </li>
            <li>
              Lossless files must be at least 16-bit, 44.1kHz. Lossy files must have a bitrate of at
              least 256kbps.
            </li>
            <li>Duration must match the timeslot ± 5 minutes.</li>
          </ul>
        </div>
        <div
          v-if="existingSlot"
          class="checkbox-area">
          <div class="checkbox-area__item">
            <Checkbox
              id="replaceMediaInput"
              v-model="timeslotForm.state.value.replaceMedia"
              binary />
            <label for="replaceMediaInput">Replace uploaded file</label>
          </div>
          <div class="checkbox-area__item">
            <Checkbox
              id="deleteMediaInput"
              v-if="existingSlot?.isPrerecorded"
              v-model="timeslotForm.state.value.deleteMedia"
              binary />
            <label for="deleteMediaInput">Delete uploaded file</label>
          </div>
        </div>
        <FileUpload
          :disabled="isSubmitting || (existingSlot && !timeslotForm.state.value.replaceMedia)"
          mode="basic"
          @remove="onFileRemove"
          @select="onFileSelect">
          <template #filelabel>
            <span v-if="timeslotForm.state.value.file">
              {{ timeslotForm.state.value.file.name }}
            </span>
            <span v-else-if="existingSlot && !timeslotForm.state.value.replaceMedia">
              {{ existingSlot?.uploadedFileName }}
            </span>
            <span v-else>No file chosen</span>
          </template>
        </FileUpload>
        <ProgressBar
          v-if="timeslotForm.state.value.file !== null && isSubmitting"
          :value="Math.floor(timeslotForm.progress.value * 100)"
          style="width: 100%">
          {{ uploadProgressText }}
        </ProgressBar>
      </FormField>
      <FormField size="m">
        <Message>
          Please let Phlank know if you have any problems with prerecorded sets; he will get it set
          up for you if you run into an issue.
        </Message>
      </FormField>
    </FormArea>
  </div>
</template>

<script lang="ts" setup>
import { formatReadableTime, parseDate, parseTime } from '@/utils/dateUtils'
import { performerRequestRules, hourlySlotRequestRules } from '@/validation/requestRules'
import {
  Checkbox,
  Divider,
  FileUpload,
  type FileUploadRemoveEvent,
  type FileUploadSelectEvent,
  InputText,
  Message,
  ProgressBar,
  Select
} from 'openvue'
import { computed, onMounted, ref, watch } from 'vue'
import { type HourlySlotRequest, type HourlySlotResponse } from '@/api/resources/hourlySlotsApi.ts'
import { type PerformerRequest, type PerformerResponse } from '@/api/resources/performersApi.ts'
import FormArea from '@/components/form/FormArea.vue'
import IftaFormField from '@/components/form/IftaFormField.vue'
import { usePerformerStore } from '@/stores/performerStore.ts'
import { alwaysValid } from '@/validation/rules/untypedRules.ts'
import { useScheduleStore } from '@/stores/scheduleStore.ts'
import FormField from '@/components/form/FormField.vue'
import { useEntityForm } from '@/composables/useEntityForm.ts'
import { addDays, addHours, addMinutes } from 'date-fns'
import { err, ok, type Result } from '@/types/result.ts'
import type { DropdownItem } from '@/types/dropdownItem.ts'
import { useLocalStorage } from '@vueuse/core'

const performers = usePerformerStore()
const schedules = useScheduleStore()

const props = defineProps<{
  scheduleId: string
  existingSlot?: HourlySlotResponse
  start: Date
}>()

const defaultStartPerformerId = computed(() => {
  if (performers.linkablePerformers.length === 1) return performers.linkablePerformers[0]!.id
  return undefined
})

const selectablePerformers = computed(() => {
  // If editing a timeslot with a non-linkable performer, only allow them in the list
  if (props.existingSlot && !selectedPerformer.value?.isLinkableToTimeslot) {
    return [selectedPerformer.value]
  }
  return performers.linkablePerformers
})

type HourlySlotFormState = HourlySlotRequest & {
  duration: number
}

const getDefaultReminderOptions = (): DropdownItem<string | null>[] => [
  { label: 'No Reminder', value: null },
  { label: '30 minutes before', value: addMinutes(props.start, -30).toISOString() },
  { label: '1 hour before', value: addHours(props.start, -1).toISOString() },
  { label: '3 hours before', value: addHours(props.start, -3).toISOString() },
  { label: '12 hours before', value: addHours(props.start, -12).toISOString() },
  { label: '1 day before', value: addDays(props.start, -1).toISOString() }
]
const reminderOptions = computed((): DropdownItem<string | null>[] => {
  const options = getDefaultReminderOptions()
  const now = new Date()
  return options.filter((option) => {
    if (option.value === null) return true

    const optionDate = parseDate(option.value)
    return optionDate > now
  })
})

const defaultReminderChoice = useLocalStorage('reminderChoice', 'No Reminder', {
  initOnMounted: true,
  listenToStorageChanges: false
})
const defaultReminderValue = computed(() => {
  const defaultOption = getDefaultReminderOptions().find(
    (option) => option.label === defaultReminderChoice.value
  )
  return defaultOption?.value ?? null
})
const updateDefaultReminderTime = (newValue: string | null) => {
  const label =
    reminderOptions.value.find((option) => option.value === newValue)?.label ?? 'No Reminder'
  timeslotForm.state.value.reminderTime = newValue
  defaultReminderChoice.value = label
}

const timeslotForm = useEntityForm<HourlySlotRequest, HourlySlotFormState, HourlySlotResponse>({
  validationRules: (formState) => {
    const rules = hourlySlotRequestRules(formState)
    return {
      ...rules,
      performerId: performers.linkablePerformers.length > 0 ? rules.performerId : alwaysValid()
    }
  },
  entity: props.existingSlot,
  formStateInitializeFn: (entity) => {
    return ref({
      scheduleId: props.scheduleId,
      startsAt: entity?.startsAt ?? props.start.toISOString(),
      duration: entity
        ? Math.round((parseTime(entity.endsAt) - parseTime(entity.startsAt)) / 3600000)
        : 1,
      endsAt: entity?.endsAt ?? addHours(props.start, 1).toISOString(),
      performerId: entity?.performerId ?? defaultStartPerformerId.value ?? '',
      subtitle: entity?.subtitle ?? '',
      file: null,
      replaceMedia: false,
      deleteMedia: false,
      reminderTime: !!entity?.reminderTime
        ? parseDate(entity.reminderTime).toISOString()
        : defaultReminderValue.value
    })
  },
  createPersistentEntityFn: schedules.createHourlySlot(props.scheduleId),
  updatePersistentEntityFn: schedules.updateHourlySlot(props.scheduleId),
  useProgress: true
})
const uploadProgressText = computed(() => {
  if (timeslotForm.progress.value >= 0.99) return 'Processing...'
  return `${Math.floor(timeslotForm.progress.value * 100)}%`
})
const selectedPerformer = computed(() => performers.getById(timeslotForm.state.value.performerId))

watch(
  () => timeslotForm.state.value.replaceMedia,
  (newValue: boolean | null, oldValue: boolean | null) => {
    if (oldValue === true && newValue === false) {
      timeslotForm.state.value.file = null
    }
  }
)

const onFileSelect = (e: FileUploadSelectEvent) => {
  timeslotForm.state.value.file = e.files.length > 0 ? (e.files[0] as File) : null
  timeslotForm.val.validateIfDirty('file')
}

const onFileRemove = (e: FileUploadRemoveEvent) => {
  if (e.files.length === 0) timeslotForm.state.value.file = null
}

const performerForm = useEntityForm<PerformerRequest, PerformerRequest, PerformerResponse>({
  validationRules: performerRequestRules,
  entity: undefined,
  formStateInitializeFn: () => {
    return ref({
      name: '',
      socialUrl: ''
    })
  },
  createPersistentEntityFn: performers.create
})

const isSubmitting = ref(false)
const submit = async (): Promise<Result> => {
  isSubmitting.value = true
  if (performers.linkablePerformers.length === 0) {
    const performerResult = await submitPerformerForm()
    if (!performerResult.isSuccess) {
      isSubmitting.value = false
      return err()
    }
  }
  const timeslotResult = await timeslotForm.submit()
  isSubmitting.value = false
  if (!timeslotResult.isSuccess) return err()
  emit('submitted')
  return ok()
}
const submitPerformerForm = async (): Promise<Result> => {
  const performerResult = await performerForm.submit()
  if (!performerResult.isSuccess) return err()
  const newPerformer = performers.linkablePerformers[0]
  if (!newPerformer) return err()
  timeslotForm.state.value.performerId = newPerformer.id
  return ok()
}

const reset = () => {
  timeslotForm.reset()
  performerForm.reset()
}

const durationOptions = computed((): DropdownItem<number>[] => {
  const options: DropdownItem<number>[] = []
  const schedule = schedules.schedules.find((schedule) => schedule.id === props.scheduleId)
  if (!schedule) return []

  const endOfSchedule = parseTime(schedule.endsAt)

  const timeslots = schedule.slots
  const timeslotsFollowingCurrent = timeslots
    .filter(
      (timeslot) => parseTime(timeslot.startsAt) > parseTime(timeslotForm.state.value.startsAt)
    )
    .sort((a, b) => parseTime(a.startsAt) - parseTime(b.startsAt))
  const nextBoundaryTime =
    timeslotsFollowingCurrent.length > 0
      ? parseTime(timeslotsFollowingCurrent[0]!.startsAt)
      : endOfSchedule
  const maxDurationHours = Math.floor(
    (nextBoundaryTime - parseTime(timeslotForm.state.value.startsAt)) / 3600000 // to N of hours
  )
  for (let i = 1; i <= 3; i++) {
    if (maxDurationHours >= i) {
      options.push({
        label: `${i} hour${i > 1 ? 's' : ''}`,
        value: i
      })
    }
  }
  return options
})

const emit = defineEmits<{
  submitted: []
}>()

defineExpose({
  isSubmitting,
  submit,
  reset
})

onMounted(() => {
  reset()
})
</script>

<style lang="scss">
@use '@/assets/styles/variables';

.timeslot-form__file-upload {
  div.form-field__input {
    gap: variables.$space-l;
  }

  &__help-text {
    display: flex;
    flex-direction: column;

    ul {
      margin: variables.$space-s;
    }
  }
}
</style>
