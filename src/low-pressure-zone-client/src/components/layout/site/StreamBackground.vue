<template>
  <div
    class="stream-background"
    aria-hidden="true">
    <Transition
      name="stream-background-fade"
      @after-leave="releaseBackground">
      <div
        v-if="backgroundUrl"
        :key="backgroundUrl"
        class="stream-background__image"
        :data-url="backgroundUrl"
        :style="{
          backgroundImage: `linear-gradient(rgb(0 0 0 / 35%), rgb(0 0 0 / 35%)), url('${backgroundUrl}')`
        }" />
    </Transition>
  </div>
</template>

<script lang="ts" setup>
import { onBeforeUnmount, ref, watch } from 'vue'

const props = defineProps<{ image: Blob | null }>()
const backgroundUrl = ref<string | null>(null)
const urls = new Set<string>()

watch(
  () => props.image,
  (image) => {
    backgroundUrl.value = image ? URL.createObjectURL(image) : null
    if (backgroundUrl.value) urls.add(backgroundUrl.value)
  },
  { immediate: true }
)

const releaseBackground = (element: Element) => {
  const url = (element as HTMLElement).dataset.url
  if (url && urls.delete(url)) URL.revokeObjectURL(url)
}

onBeforeUnmount(() => {
  for (const url of urls) URL.revokeObjectURL(url)
  urls.clear()
})
</script>

<style lang="scss">
.stream-background {
  position: fixed;
  inset: 0;
  z-index: -1;
  pointer-events: none;

  &__image {
    position: absolute;
    inset: 0;
    background-position: center;
    background-size: cover;
  }
}

.stream-background-fade-enter-active,
.stream-background-fade-leave-active {
  transition: opacity 2s ease;
}

.stream-background-fade-enter-from,
.stream-background-fade-leave-to {
  opacity: 0;
}

@media (prefers-reduced-motion: reduce) {
  .stream-background-fade-enter-active,
  .stream-background-fade-leave-active {
    transition: none;
  }
}
</style>
