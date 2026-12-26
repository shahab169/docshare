<script setup lang="ts">
import type { Editor } from '@tiptap/vue-3'
import { Bold, ChevronDown, Italic, List, ListOrdered, Redo2, Underline, Undo2 } from '@lucide/vue'
import { computed } from 'vue'
import IconTooltip from '@/components/display/IconTooltip.vue'
import { Button } from '@/components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'

const props = defineProps<{ editor: Editor }>()

const HEADINGS = [1, 2, 3] as const

const textStyle = computed(() => {
  const level = HEADINGS.find(item => props.editor.isActive('heading', { level: item }))
  return level ? `Heading ${level}` : 'Paragraph'
})

const marks = computed(() => [
  { name: 'bold', label: 'Bold', keys: 'Ctrl+B', icon: Bold, run: () => props.editor.chain().focus().toggleBold().run() },
  { name: 'italic', label: 'Italic', keys: 'Ctrl+I', icon: Italic, run: () => props.editor.chain().focus().toggleItalic().run() },
  { name: 'underline', label: 'Underline', keys: 'Ctrl+U', icon: Underline, run: () => props.editor.chain().focus().toggleUnderline().run() },
])
const lists = computed(() => [
  { name: 'bulletList', label: 'Bulleted list', keys: 'Ctrl+Shift+8', icon: List, run: () => props.editor.chain().focus().toggleBulletList().run() },
  { name: 'orderedList', label: 'Numbered list', keys: 'Ctrl+Shift+7', icon: ListOrdered, run: () => props.editor.chain().focus().toggleOrderedList().run() },
])
</script>

<!-- Buttons keep the text selection: mousedown would otherwise move the focus out of the document. -->
<template>
  <div role="toolbar" aria-label="Formatting" class="flex flex-wrap items-center justify-center gap-1 border-b bg-card px-3 py-1.5">
    <DropdownMenu>
      <IconTooltip label="Text style" wrap>
        <DropdownMenuTrigger as-child>
          <Button variant="ghost" size="sm" class="w-[118px] justify-between" aria-label="Text style" data-test="text-style">
            {{ textStyle }}
            <ChevronDown aria-hidden="true" />
          </Button>
        </DropdownMenuTrigger>
      </IconTooltip>
      <DropdownMenuContent align="start" class="min-w-[160px]" @close-auto-focus.prevent="editor.commands.focus()">
        <DropdownMenuItem data-test="style-paragraph" @select="editor.chain().focus().setParagraph().run()">
          Paragraph
        </DropdownMenuItem>
        <DropdownMenuItem v-for="level in HEADINGS" :key="level" :data-test="`style-heading-${level}`" @select="editor.chain().focus().setHeading({ level }).run()">
          Heading {{ level }}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>

    <template v-for="(group, index) in [marks, lists]" :key="index">
      <span class="mx-1 h-5 border-l" aria-hidden="true" />
      <IconTooltip v-for="item in group" :key="item.name" :label="`${item.label} (${item.keys})`" wrap>
        <Button
          variant="ghost"
          size="icon-sm"
          :aria-label="item.label"
          :aria-pressed="editor.isActive(item.name)"
          class="aria-pressed:bg-primary aria-pressed:text-primary-foreground"
          :data-test="`format-${item.name}`"
          @mousedown.prevent
          @click="item.run"
        >
          <component :is="item.icon" />
        </Button>
      </IconTooltip>
    </template>

    <span class="mx-1 h-5 border-l" aria-hidden="true" />
    <IconTooltip label="Undo (Ctrl+Z)" wrap>
      <Button variant="ghost" size="icon-sm" aria-label="Undo" :disabled="!editor.can().undo()" @mousedown.prevent @click="editor.chain().focus().undo().run()">
        <Undo2 />
      </Button>
    </IconTooltip>
    <IconTooltip label="Redo (Ctrl+Y)" wrap>
      <Button variant="ghost" size="icon-sm" aria-label="Redo" :disabled="!editor.can().redo()" @mousedown.prevent @click="editor.chain().focus().redo().run()">
        <Redo2 />
      </Button>
    </IconTooltip>
  </div>
</template>
