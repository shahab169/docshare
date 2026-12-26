import type { DocumentDetails } from '@/services/documents'
import type { LiveDocument, LiveHandlers, LiveViewer } from '@/services/liveDocument'
import { flushPromises } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { effectScope } from 'vue'
import { ApiError } from '@/api/errors'
import { getDocument, saveDocument } from '@/services/documents'
import { connectToDocument } from '@/services/liveDocument'
import { useAuthStore } from '@/stores/auth'
import { IDLE_MS, SAVE_AT_LEAST_MS, SAVE_PAUSE_MS, useDocumentSession } from './useDocumentSession'

vi.mock('@/services/documents')
vi.mock('@/services/liveDocument')

const ava = { id: 'ava', fullName: 'Ava Stone', email: 'ava@example.com' }
const me: LiveViewer = { connectionId: 'me', userId: 'ava', fullName: 'Ava Stone' }
const ben: LiveViewer = { connectionId: 'b', userId: 'ben', fullName: 'Ben Carter' }
const doc = (version = 1, content = '<p>Saved</p>'): DocumentDetails =>
  ({ id: '1', title: 'Plan', content, owner: ava, access: 'Owner', version, createdAt: '', updatedAt: '' })

const live = { join: vi.fn(), startEditing: vi.fn(), sendChange: vi.fn(), stopEditing: vi.fn(), close: vi.fn() }
let on: LiveHandlers
let scope = effectScope()

function joined(change: Partial<LiveDocument> = {}): LiveDocument {
  return { connectionId: 'me', document: doc(), viewers: [me, ben], sequence: 0, ...change }
}

async function open(change?: Partial<LiveDocument>) {
  live.join.mockResolvedValue(joined(change))
  scope = effectScope()
  const session = scope.run(useDocumentSession)!
  await session.open('1')
  on.connected()
  await flushPromises()
  return session
}
const after = (ms: number) => vi.advanceTimersByTimeAsync(ms)

describe('useDocumentSession', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    setActivePinia(createPinia())
    useAuthStore().user = ava
    vi.mocked(connectToDocument).mockReset().mockImplementation((_id, handlers) => {
      on = handlers
      return live
    })
    live.close.mockReset()
    live.sendChange.mockReset().mockResolvedValue(undefined)
    live.stopEditing.mockReset().mockResolvedValue(undefined)
    live.startEditing.mockReset().mockResolvedValue({ started: true, editor: me, version: 1 })
    vi.mocked(getDocument).mockReset().mockResolvedValue(doc())
    let version = 1
    vi.mocked(saveDocument).mockReset().mockImplementation(async (_id, title, content) => ({ ...doc(++version, content), title }))
  })
  afterEach(() => {
    scope.stop()
    vi.useRealTimers()
  })

  it('claims the document at the first keystroke, shows typing to the others and saves after a pause', async () => {
    const session = await open()
    session.setContent('<p>A</p>')
    await flushPromises()
    session.setContent('<p>AB</p>')
    session.setContent('<p>ABC</p>')
    await after(200)
    expect(live.startEditing).toHaveBeenCalledTimes(1)
    expect(live.startEditing).toHaveBeenCalledWith(1)
    expect(live.sendChange.mock.calls).toEqual([['Plan', '<p>A</p>'], ['Plan', '<p>ABC</p>']])
    expect(saveDocument).not.toHaveBeenCalled()

    await after(SAVE_PAUSE_MS)
    expect(vi.mocked(saveDocument).mock.calls).toEqual([['1', 'Plan', '<p>ABC</p>', 1]])
    session.setContent('<p>D</p>')
    await after(SAVE_PAUSE_MS)
    expect(saveDocument).toHaveBeenLastCalledWith('1', 'Plan', '<p>D</p>', 2)
  })

  it('also saves while typing goes on without a pause', async () => {
    const session = await open()
    for (let time = 0; time <= SAVE_AT_LEAST_MS; time += 500) {
      session.setContent(`<p>${time}</p>`)
      await after(500)
    }
    expect(saveDocument).toHaveBeenCalledTimes(1)
  })

  it('lets others edit after a while without typing, without reloading its own text', async () => {
    const session = await open()
    session.setContent('<p>A</p>')
    await after(IDLE_MS)
    expect(live.stopEditing).toHaveBeenCalledTimes(1)
    vi.mocked(getDocument).mockClear()
    on.EditorChanged({ documentId: '1', sequence: 9 })
    expect(getDocument).not.toHaveBeenCalled()

    session.setContent('<p>B</p>')
    await flushPromises()
    expect(live.startEditing).toHaveBeenLastCalledWith(2)
  })

  it('follows someone else read-only and never saves, then goes back to the saved text', async () => {
    const session = await open()
    on.EditorChanged({ documentId: '1', editor: ben, sequence: 1 })
    expect(session.editable.value).toBe(false)
    on.ContentChanged({ documentId: '1', title: 'Plan B', content: '<p>Live</p>', editor: ben, sequence: 3 })
    on.ContentChanged({ documentId: '1', title: 'Old', content: '<p>Old</p>', editor: ben, sequence: 2 })
    expect([session.title.value, session.content.value]).toEqual(['Plan B', '<p>Live</p>'])
    await after(IDLE_MS)
    expect(saveDocument).not.toHaveBeenCalled()

    vi.mocked(getDocument).mockResolvedValue(doc(2, '<p>Final</p>'))
    on.EditorChanged({ documentId: '1', sequence: 4 })
    expect(session.editable.value).toBe(false)
    await flushPromises()
    expect(session.content.value).toBe('<p>Final</p>')
    expect(session.editable.value).toBe(true)
  })

  it('shows what is being typed when joining in the middle, and who is here', async () => {
    const session = await open({ document: doc(1, '<p>Half</p>'), editor: ben, sequence: 5 })
    expect(session.content.value).toBe('<p>Half</p>')
    expect(session.lockedBy.value?.fullName).toBe('Ben Carter')
    expect(session.others.value).toEqual([ben])
  })

  it('applies events that arrive before the join is answered', async () => {
    let answer!: (value: LiveDocument) => void
    const session = await open()
    live.join.mockReturnValue(new Promise(resolve => answer = resolve))
    on.connected()
    on.ContentChanged({ documentId: '1', title: 'Plan', content: '<p>Newer</p>', editor: ben, sequence: 8 })
    expect(session.content.value).toBe('<p>Saved</p>')
    answer(joined({ editor: ben, sequence: 7, document: doc(1, '<p>Older</p>') }))
    await flushPromises()
    expect(session.content.value).toBe('<p>Newer</p>')
  })

  it('keeps the typed text when someone else was first', async () => {
    live.startEditing.mockResolvedValue({ started: false, editor: ben, version: 1 })
    const session = await open()
    session.setContent('<p>Mine</p>')
    await after(IDLE_MS)
    expect(session.conflict.value).toEqual({ by: 'Ben Carter' })
    expect(session.content.value).toBe('<p>Mine</p>')
    expect(session.editable.value).toBe(false)
    expect(saveDocument).not.toHaveBeenCalled()
  })

  it('claims again and saves after the connection comes back', async () => {
    const session = await open()
    vi.mocked(saveDocument).mockRejectedValueOnce(new ApiError(0, 'Network error', 'x'))
    session.setContent('<p>A</p>')
    await flushPromises()
    on.disconnected()
    await after(SAVE_PAUSE_MS)
    expect(session.saveError.value).toBe('x')

    live.join.mockResolvedValue(joined({ connectionId: 'me2' }))
    on.connected()
    await after(SAVE_PAUSE_MS)
    expect(live.startEditing).toHaveBeenCalledTimes(2)
    expect(session.unsaved.value).toBe(false)
    expect(session.saveError.value).toBeNull()
  })

  it('lets others edit after reconnecting, also when typing stopped long before', async () => {
    const session = await open()
    on.disconnected()
    vi.mocked(saveDocument).mockRejectedValueOnce(new ApiError(0, 'Network error', 'x'))
    session.setContent('<p>A</p>')
    await after(IDLE_MS * 2)
    expect(live.stopEditing).not.toHaveBeenCalled()

    on.connected()
    await after(IDLE_MS)
    expect(session.unsaved.value).toBe(false)
    expect(live.stopEditing).toHaveBeenCalledTimes(1)
  })

  it('keeps trying to save before it lets others edit', async () => {
    const session = await open()
    vi.mocked(saveDocument)
      .mockRejectedValueOnce(new ApiError(500, 'Error', 'x'))
      .mockRejectedValueOnce(new ApiError(500, 'Error', 'x'))
    session.setContent('<p>A</p>')
    await after(IDLE_MS)
    expect(live.stopEditing).not.toHaveBeenCalled()
    await after(IDLE_MS)
    expect(session.unsaved.value).toBe(false)
    expect(live.stopEditing).toHaveBeenCalledTimes(1)
  })

  it('does not save over changes made while it was offline', async () => {
    const session = await open()
    on.disconnected()
    vi.mocked(saveDocument).mockRejectedValue(new ApiError(0, 'Network error', 'x'))
    session.setContent('<p>Offline</p>')
    await after(SAVE_PAUSE_MS)
    vi.mocked(saveDocument).mockClear()
    live.join.mockResolvedValue(joined({ document: doc(4, '<p>Theirs</p>') }))
    on.connected()
    await after(SAVE_AT_LEAST_MS)
    expect(session.conflict.value).toEqual({ by: null })
    expect(session.saveError.value).toBeNull()
    expect(session.content.value).toBe('<p>Offline</p>')
    expect(saveDocument).not.toHaveBeenCalled()
  })

  it('saves by itself without looking busy, and looks busy when the user saves', async () => {
    const session = await open()
    let answer!: (value: DocumentDetails) => void
    const slow = () => new Promise<DocumentDetails>(resolve => answer = resolve)
    vi.mocked(saveDocument).mockImplementationOnce(slow)
    session.setContent('<p>A</p>')
    await after(SAVE_PAUSE_MS)
    expect(saveDocument).toHaveBeenCalledTimes(1)
    expect(session.saving.value).toBe(false)
    answer(doc(2, '<p>A</p>'))
    await flushPromises()

    vi.mocked(saveDocument).mockImplementationOnce(slow)
    session.setContent('<p>B</p>')
    const saved = session.save()
    await flushPromises()
    expect(session.saving.value).toBe(true)
    answer(doc(3, '<p>B</p>'))
    expect(await saved).toBe(true)
    expect(session.saving.value).toBe(false)
  })

  it('shows a save by someone else without leaving the document', async () => {
    const session = await open()
    vi.mocked(getDocument).mockClear()
    const saved = (version: number, content: string) => on.DocumentSaved({ documentId: '1', title: 'Plan', content, version, updatedAt: '' })
    saved(2, '<p>Theirs</p>')
    expect([session.content.value, session.editable.value]).toEqual(['<p>Theirs</p>', true])

    // While they type, the live text stays; when they stop, the saved text counts.
    on.EditorChanged({ documentId: '1', editor: ben, sequence: 1 })
    on.ContentChanged({ documentId: '1', title: 'Plan', content: '<p>Theirs, more</p>', editor: ben, sequence: 2 })
    saved(3, '<p>Theirs, mor</p>')
    expect(session.content.value).toBe('<p>Theirs, more</p>')
    on.EditorChanged({ documentId: '1', sequence: 3 })
    expect([session.content.value, session.editable.value]).toEqual(['<p>Theirs, mor</p>', true])
    expect(session.state.value).toBe('ready')
    expect(getDocument).not.toHaveBeenCalled()
  })

  it('stops an editor who is made a viewer, keeps what they typed, and lets them edit again later', async () => {
    const session = await open()
    session.setContent('<p>Mine</p>')
    await flushPromises()
    on.AccessChanged({ documentId: '1', access: 'View' })
    on.EditorChanged({ documentId: '1', sequence: 5 })
    await after(IDLE_MS)
    expect(session.editable.value).toBe(false)
    expect(session.conflict.value?.viewOnly).toBe(true)
    expect(session.content.value).toBe('<p>Mine</p>')
    expect(saveDocument).not.toHaveBeenCalled()

    vi.mocked(getDocument).mockResolvedValue({ ...doc(), access: 'View' })
    await session.showLatest()
    expect(session.editable.value).toBe(false)
    on.connected()
    live.join.mockResolvedValue(joined({ document: { ...doc(), access: 'View' } }))
    await flushPromises()
    on.AccessChanged({ documentId: '1', access: 'Edit' })
    await flushPromises()
    expect(session.editable.value).toBe(true)
  })

  it('closes the document when access is removed', async () => {
    const session = await open()
    on.AccessRemoved({ documentId: '1' })
    expect(session.state.value).toBe('denied')
    expect(live.close).toHaveBeenCalled()
  })
})
