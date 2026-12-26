import type { DocumentAccess, DocumentDetails } from '@/services/documents'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h } from 'vue'
import { createMemoryHistory, createRouter, RouterView } from 'vue-router'
import { ApiError } from '@/api/errors'
import ConfirmDialog from '@/components/feedback/ConfirmDialog.vue'
import { connectToDocument } from '@/services/liveDocument'
import { createDocument, getDocument, listShares, saveDocument } from '@/services/documents'
import { useAuthStore } from '@/stores/auth'
import DocumentEditor from './components/DocumentEditor.vue'
import DocumentView from './DocumentView.vue'

vi.mock('@/services/documents')
vi.mock('@/services/liveDocument')

const owner = { id: 'ava', fullName: 'Ava Stone', email: 'ava@example.com' }
function doc(access: DocumentAccess = 'Owner', change: Partial<DocumentDetails> = {}): DocumentDetails {
  return { id: '1', title: 'Launch plan', content: '<p>Hello</p>', owner, access, version: 1, createdAt: '', updatedAt: '', ...change }
}

async function open(path: string) {
  const empty = { template: '<div />' }
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/documents', name: 'my-documents', component: empty },
      { path: '/documents/shared', name: 'shared-documents', component: empty },
      { path: '/documents/new', name: 'new-document', component: DocumentView },
      { path: '/documents/:id', name: 'document', component: DocumentView },
    ],
  })
  await router.push(path)
  const view = mount({ render: () => h(RouterView) }, { global: { plugins: [router] } })
  await flushPromises()
  const type = async (html: string) => {
    view.findComponent(DocumentEditor).vm.$emit('change', html)
    await flushPromises()
  }
  const click = async (name: string) => {
    await view.find(`[data-test="${name}"]`).trigger('click')
    await flushPromises()
  }
  return { view, router, type, click, status: () => view.find('[data-test="save-status"]').text() }
}

describe('DocumentView', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    const auth = useAuthStore()
    auth.token = 't'
    auth.user = owner
    // No live connection here; useDocumentSession.spec.ts covers it.
    vi.mocked(connectToDocument).mockReset().mockReturnValue({ close: vi.fn() } as never)
    vi.mocked(getDocument).mockReset().mockResolvedValue(doc())
    vi.mocked(saveDocument).mockReset().mockImplementation(async (id, title, content) => doc('Owner', { id, title, content }))
    vi.mocked(createDocument).mockReset().mockImplementation(async (title, content) => doc('Owner', { id: '9', title: title || 'Untitled document', content }))
    vi.mocked(listShares).mockReset().mockResolvedValue([])
  })

  it('opens a document and saves its title and text together', async () => {
    const { view, type, click, status } = await open('/documents/1')
    expect(view.text()).toContain('Hello')
    expect(status()).toBe('Saved')

    await view.find('[data-test="title"]').setValue('New name')
    await type('<p>Changed</p>')
    expect(status()).toBe('Saving…')
    await click('save')
    expect(saveDocument).toHaveBeenCalledWith('1', 'New name', '<p>Changed</p>', 1)
    expect(status()).toBe('Saved')
  })

  it('stores a new document on its first save, then keeps saving the same one', async () => {
    const { view, router, type, click } = await open('/documents/new')
    expect(createDocument).not.toHaveBeenCalled()
    await type('<p>First</p>')
    await click('save')
    expect(createDocument).toHaveBeenCalledWith('', '<p>First</p>')
    expect(router.currentRoute.value.path).toBe('/documents/9')
    expect((view.find('[data-test="title"]').element as HTMLInputElement).value).toBe('Untitled document')
    expect(getDocument).not.toHaveBeenCalled()

    await type('<p>Second</p>')
    await click('save')
    expect(createDocument).toHaveBeenCalledTimes(1)
    expect(saveDocument).toHaveBeenCalledWith('9', 'Untitled document', '<p>Second</p>', 1)
  })

  it('counts typing during the first save as unsaved, without asking to leave', async () => {
    let answer!: (value: DocumentDetails) => void
    vi.mocked(createDocument).mockReturnValue(new Promise(resolve => answer = resolve))
    const { view, router, type, click, status } = await open('/documents/new')
    await type('<p>One</p>')
    await click('save')
    await type('<p>One two</p>')
    answer(doc('Owner', { id: '9' }))
    await flushPromises()
    expect(router.currentRoute.value.path).toBe('/documents/9')
    expect(view.findComponent(ConfirmDialog).props('open')).toBe(false)
    expect(status()).toBe('Saving…')
  })

  it('keeps the text on screen when a save fails, and can try again', async () => {
    vi.mocked(saveDocument).mockRejectedValueOnce(new ApiError(0, 'Network error', 'The server could not be reached.'))
    const { view, type, click, status } = await open('/documents/1')
    await type('<p>Changed</p>')
    await click('save')
    expect(status()).toBe('Changes not saved')
    expect(view.text()).toContain('The server could not be reached.')
    await click('retry-save')
    expect(status()).toBe('Saved')
  })

  it('saves before leaving, also for a new document', async () => {
    const { router, type } = await open('/documents/new')
    await type('<p>Quick note</p>')
    await router.push('/documents')
    expect(createDocument).toHaveBeenCalledTimes(1)
    expect(router.currentRoute.value.path).toBe('/documents')
  })

  it('keeps a conflicting version as a copy', async () => {
    vi.mocked(saveDocument).mockRejectedValueOnce(new ApiError(409, 'Not saved', 'Outdated'))
    const { view, router, type, click } = await open('/documents/1')
    await type('<p>Mine</p>')
    await click('save')
    expect(view.find('[data-test="conflict"]').text()).toContain('changed somewhere else')
    expect(view.find('.document-text').attributes('contenteditable')).toBe('false')
    await click('keep-copy')
    expect(createDocument).toHaveBeenCalledWith('Launch plan (my copy)', '<p>Mine</p>')
    expect(router.currentRoute.value.path).toBe('/documents/9')
  })

  it('asks before leaving when the changes can\'t be saved', async () => {
    vi.mocked(saveDocument).mockRejectedValue(new ApiError(0, 'Network error', 'x'))
    const { view, router, type } = await open('/documents/1')
    await type('<p>Changed</p>')
    const stay = router.push('/documents')
    await flushPromises()
    expect(view.findComponent(ConfirmDialog).props('open')).toBe(true)
    view.findComponent(ConfirmDialog).vm.$emit('cancel')
    await stay
    expect(router.currentRoute.value.path).toBe('/documents/1')

    const go = router.push('/documents')
    await flushPromises()
    view.findComponent(ConfirmDialog).vm.$emit('confirm')
    await go
    expect(router.currentRoute.value.path).toBe('/documents')
  })

  it('lets someone it is shared with edit, but not rename or share', async () => {
    vi.mocked(getDocument).mockResolvedValue(doc('Edit'))
    const { view } = await open('/documents/1')
    expect(view.find('input[data-test="title"]').exists()).toBe(false)
    expect(view.find('[data-test="open-share"]').exists()).toBe(false)
    expect(view.find('[data-test="save"]').exists()).toBe(true)
    expect(view.text()).toContain('Shared by Ava Stone')
  })

  it('shows a view-only document without a toolbar or Save', async () => {
    vi.mocked(getDocument).mockResolvedValue(doc('View'))
    const { view } = await open('/documents/1')
    expect(view.find('[role="toolbar"]').exists()).toBe(false)
    expect(view.find('[data-test="save"]').exists()).toBe(false)
    expect(view.find('.document-text').attributes('contenteditable')).toBe('false')
  })

  it('says so when the document is not shared with this user', async () => {
    vi.mocked(getDocument).mockRejectedValue(new ApiError(404, 'Not Found', 'x'))
    const { view } = await open('/documents/1')
    expect(view.find('[data-test="denied"]').text()).toContain('ava@example.com')
  })
})
