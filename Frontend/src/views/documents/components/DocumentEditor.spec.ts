import type { Editor } from '@tiptap/vue-3'
import { EditorContent } from '@tiptap/vue-3'
import { flushPromises, mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import DocumentEditor from './DocumentEditor.vue'

async function open(content: string) {
  const view = mount(DocumentEditor, { props: { content, editable: true, toolbar: false }, attachTo: document.body })
  await flushPromises()
  return { view, editor: view.findComponent(EditorContent).props('editor') as Editor }
}

describe('DocumentEditor', () => {
  it('keeps the selection and the untouched text when new text arrives', async () => {
    const { view, editor } = await open('<p>One</p><p>Two</p><p>Three</p>')
    editor.commands.setTextSelection({ from: 12, to: 14 })
    const last = view.findAll('p')[2]!.element
    await view.setProps({ content: '<p>One and more</p><p>Two</p><p>Three</p>' })
    expect(editor.getHTML()).toBe('<p>One and more</p><p>Two</p><p>Three</p>')
    expect(editor.state.doc.textBetween(editor.state.selection.from, editor.state.selection.to)).toBe('hr')
    expect(view.findAll('p')[2]!.element).toBe(last)
    expect(view.emitted('change')).toBeUndefined()
    expect(editor.can().undo()).toBe(false)
  })

  it.each([
    ['<p>aa</p>', '<p>aaaa</p>'],
    ['<p>aaaa</p>', '<p>aa</p>'],
    ['<p>Text</p>', ''],
    ['', '<h1>Title</h1><ul><li><p>a</p></li><li><p>a</p></li></ul><p></p>'],
    ['<ul><li><p>a</p></li></ul><p>b</p>', '<ol><li><p>a</p></li></ol><p>b</p>'],
    ['<p>Bold</p>', '<p><strong>Bold</strong></p>'],
  ])('turns %s into %s', async (from, to) => {
    const { view, editor } = await open(from)
    await view.setProps({ content: to })
    expect(editor.getHTML()).toBe(to || '<p></p>')
    expect(view.emitted('change')).toBeUndefined()
  })
})
