<script setup lang="ts">
import { FileText, X } from '@lucide/vue'
import { ref } from 'vue'
import IconTooltip from '@/components/display/IconTooltip.vue'
import { Button } from '@/components/ui/button'
import { formatFileSize } from '@/lib/format'

/**
 * One file, chosen or dropped. Attributes from FormField (id, aria-invalid, aria-describedby) go to the drop zone.
 * It does not check the file: the form and the server do.
 *
 *   <FileField v-model="file" v-bind="field" accept=".txt,.md" hint=".txt or .md, up to 1 MB" />
 */
defineOptions({ inheritAttrs: false })
defineProps<{ accept?: string, hint?: string }>()
const model = defineModel<File | null>({ default: null })

const input = ref<HTMLInputElement | null>(null)
const over = ref(false)

function take(files: FileList | null | undefined) {
  const file = files?.[0]
  if (file)
    model.value = file
  // So that choosing the same file again after removing it is noticed.
  if (input.value)
    input.value.value = ''
}

function drop(event: DragEvent) {
  over.value = false
  take(event.dataTransfer?.files)
}
</script>

<template>
  <input ref="input" type="file" class="sr-only" tabindex="-1" aria-hidden="true" :accept="accept" data-test="file-input" @change="take(($event.target as HTMLInputElement).files)">
  <div
    v-if="model"
    v-bind="$attrs"
    :class="['flex items-center gap-3 rounded-xl border px-3.5 py-3', $attrs['aria-invalid'] && 'border-danger']"
    tabindex="-1"
    data-test="file-chosen"
  >
    <FileText class="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
    <span class="flex min-w-0 flex-1 flex-col">
      <span class="truncate font-medium">{{ model.name }}</span>
      <span class="text-xs text-muted-foreground">{{ formatFileSize(model.size) }}</span>
    </span>
    <IconTooltip label="Remove file">
      <Button type="button" variant="ghost" size="icon-sm" aria-label="Remove file" data-test="file-remove" @click="model = null">
        <X />
      </Button>
    </IconTooltip>
  </div>
  <button
    v-else
    v-bind="$attrs"
    type="button"
    :class="[
      'flex w-full flex-col items-center gap-1 rounded-xl border border-dashed px-4 py-8 text-center text-[13px] outline-none hover:border-foreground focus-visible:ring-3 focus-visible:ring-ring/20',
      $attrs['aria-invalid'] ? 'border-danger' : over ? 'border-foreground bg-muted' : 'border-input',
    ]"
    data-test="file-choose"
    @click="input?.click()"
    @dragover.prevent="over = true"
    @dragleave="over = false"
    @drop.prevent="drop"
  >
    <span class="font-medium">Choose a file or drop it here</span>
    <span v-if="hint" class="text-xs text-muted-foreground">{{ hint }}</span>
  </button>
</template>
