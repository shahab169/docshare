<script setup lang="ts">
import { Placeholder } from '@tiptap/extensions'
import StarterKit from '@tiptap/starter-kit'
import { createDocument, EditorContent, useEditor } from '@tiptap/vue-3'
import { watch } from 'vue'
import EditorToolbar from './EditorToolbar.vue'

/**
 * The rich text of one document, as HTML. Every change the user makes is emitted; a new `content` from outside is
 * shown without emitting. Give it a `key` to open another document, so undo can't cross documents.
 */
const props = defineProps<{
  content: string
  editable: boolean
  /** Whether this user may ever edit it; without it there is no toolbar. */
  toolbar: boolean
  /** Shown in place of the toolbar, such as who is editing. */
  notice?: string
  /** Greys out the toolbar while editing is off for longer than a moment. */
  dimmed?: boolean
}>()
const emit = defineEmits<{ change: [html: string] }>()

const editor = useEditor({
  content: props.content,
  editable: props.editable,
  extensions: [
    StarterKit.configure({ link: { openOnClick: false } }),
    Placeholder.configure({ placeholder: 'Start writing…' }),
  ],
  editorProps: {
    attributes: { 'class': 'document-text min-h-[60vh]', 'role': 'textbox', 'aria-multiline': 'true', 'aria-label': 'Document text' },
  },
  onUpdate: () => emit('change', currentHtml()),
})

// An empty editor still holds one empty paragraph; that counts as nothing.
function currentHtml() {
  return !editor.value || editor.value.isEmpty ? '' : editor.value.getHTML()
}

watch(() => props.content, (html) => {
  if (html !== currentHtml())
    showOutside(html)
})

/** Replaces only the part that changed, so the reader's selection and scroll position stay where they are. */
function showOutside(html: string) {
  if (!editor.value)
    return
  const { doc, tr } = editor.value.state
  const next = createDocument(html, editor.value.schema)
  const start = doc.content.findDiffStart(next.content)
  const end = doc.content.findDiffEnd(next.content)
  if (start === null || !end)
    return
  // Repeated text can make the two ends overlap the start.
  const overlap = Math.max(0, start - Math.min(end.a, end.b))
  tr.replace(start, end.a + overlap, next.slice(start, end.b + overlap))
  if (tr.doc.eq(next))
    // Someone else's typing must not be undone from here.
    editor.value.view.dispatch(tr.setMeta('addToHistory', false).setMeta('preventUpdate', true))
  else
    editor.value.chain().setMeta('addToHistory', false).setContent(html, { emitUpdate: false }).run()
}

// Turning editing off takes the focus away; give it back unless the user went elsewhere.
let hadFocus = false
watch(() => props.editable, (value) => {
  if (!value)
    hadFocus = !!editor.value?.isFocused
  editor.value?.setEditable(value, false)
  if (value && hadFocus && document.activeElement === document.body)
    editor.value?.view.focus()
}, { flush: 'post' })
</script>

<template>
  <div v-if="toolbar || notice" class="sticky top-16 z-10">
    <p v-if="notice" role="status" class="flex min-h-[45px] items-center justify-center border-b bg-card px-4 py-2 text-center text-[13px]" data-test="notice">
      {{ notice }}
    </p>
    <EditorToolbar v-else-if="editor" :editor="editor" :inert="!editable" :class="dimmed && 'opacity-60'" />
  </div>
  <div class="px-3 py-6 md:px-6 md:py-8">
    <div class="mx-auto w-full max-w-[816px] rounded-xl border bg-card px-5 py-8 md:px-16 md:py-14">
      <EditorContent :editor="editor" />
    </div>
  </div>
</template>
