<template>
  <div
    ref="formAreaRef"
    class="form-area">
    <div
      v-if="header"
      class="form-area__header">
      <slot name="header">
        <h4>{{ header }}</h4>
      </slot>
    </div>
    <div :class="`form-area__fields ${useSingleColumn ? 'form-area__fields--single-column' : ''}`">
      <slot></slot>
    </div>
    <div
      :class="`form-area__actions ${useSingleColumn ? 'form-area__actions--single-column' : ''}`">
      <slot name="actions"></slot>
    </div>
  </div>
</template>

<script lang="ts" setup>
import { computed, onMounted, ref, useTemplateRef } from 'vue'
import { clamp, useResizeObserver } from '@vueuse/core'
import { mobileWidth } from '@/constants/size.ts'

const formAreaRef = useTemplateRef('formAreaRef')
const width = ref(0)

const props = withDefaults(
  defineProps<{
    header?: string
    isSingleColumn?: boolean
    alignActions?: 'left' | 'right'
    maxColumns?: number
  }>(),
  {
    isSingleColumn: false,
    alignActions: 'left',
    maxColumns: 99
  }
)

const useSingleColumn = computed(() => props.isSingleColumn || width.value <= 402)

onMounted(() => {
  if (formAreaRef.value) {
    width.value = Math.min(formAreaRef.value.offsetWidth, maxWidthFromColumns.value)
  }
})

useResizeObserver(formAreaRef, (entries) => {
  const entry = entries[0]
  width.value = Math.min(entry!.contentRect.width, maxWidthFromColumns.value)
})

const columnWidth = 80
const gapWidth = 20
const columns = computed(() => {
  if (width.value <= mobileWidth - 40) {
    return clamp(Math.floor(width.value / (columnWidth + gapWidth)), 1, 4)
  }
  return clamp(Math.floor(width.value / (columnWidth + gapWidth)), 1, props.maxColumns ?? 99)
})
const maxWidthFromColumns = computed(() => {
  return (columnWidth + gapWidth) * props.maxColumns
})
const maxWidthFromColumnsPx = computed(() => {
  return maxWidthFromColumns.value + 'px'
})
const widthPx = computed(() => {
  if (width.value <= mobileWidth - 40) {
    return width.value + 'px'
  }
  return width.value - (width.value % columnWidth) + 'px'
})
const gridColsStyle = computed(() => `repeat(${columns.value}, 1fr)`)
const actionColumnDirection = computed(() => (props.alignActions === 'left' ? 'ltr' : 'rtl'))
const actionColumnSpan = computed(() => `span ${columns.value <= 4 ? 1 : 2}`)
</script>

<style lang="scss">
@use '@/assets/styles/variables';

.form-area {
  &__fields {
    width: min(v-bind(widthPx), 100%, v-bind(maxWidthFromColumnsPx));
    display: grid;
    grid-template-columns: v-bind(gridColsStyle);
    column-gap: variables.$space-l;
    column-width: v-bind(columnWidth);
    direction: ltr;

    .form-field,
    .inline-form-field {
      &--xs {
        grid-column: span min(2, v-bind(columns));
      }

      &--s {
        grid-column: span min(3, v-bind(columns));
      }

      &--m {
        grid-column: span min(4, v-bind(columns));
      }

      &--l {
        grid-column: span min(6, v-bind(columns));
      }

      &--xl {
        grid-column: span min(8, v-bind(columns));
      }

      &--full {
        grid-column: span v-bind(columns);
      }
    }

    &--single-column {
      grid-template-columns: repeat(4, 1fr);
      div.form-field {
        grid-column: span 4;
      }

      div.inline-form-field {
        grid-column: span 4;
        align-items: center;

        &--xs {
          grid-column: span 2;
        }
      }
    }
  }

  &__actions {
    width: min(v-bind(widthPx), 100%, v-bind(maxWidthFromColumnsPx));
    display: grid;
    grid-template-columns: v-bind(gridColsStyle);
    direction: v-bind(actionColumnDirection);
    column-gap: variables.$space-l;
    column-width: v-bind(columnWidth);

    &--single-column {
      display: flex;
      gap: variables.$space-m;
      flex-direction: column;
    }

    .p-button {
      grid-column: v-bind(actionColumnSpan);
    }
  }
}
</style>
