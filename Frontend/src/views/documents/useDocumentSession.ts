import type { DocumentDetails } from '@/services/documents'
import type { LiveConnection, LiveDocument, LiveEvents, LiveViewer } from '@/services/liveDocument'
import { computed, onScopeDispose, ref, shallowRef } from 'vue'
import { ApiError } from '@/api/errors'
import { createDocument, getDocument, saveDocument } from '@/services/documents'
import { connectToDocument } from '@/services/liveDocument'
import { useAuthStore } from '@/stores/auth'

/** Save this long after typing pauses, and at least this often while it goes on. */
export const SAVE_PAUSE_MS = 1_000
export const SAVE_AT_LEAST_MS = 5_000
/** Let others edit after this long without typing. */
export const IDLE_MS = 10_000
const SEND_EVERY_MS = 200

const COPY_SUFFIX = ' (my copy)'
const TITLE_MAX_LENGTH = 200

/**
 * One open document: its text, saving it, and following it live. One person edits at a time. Typing claims the
 * document, shows the text to the others and saves it; everyone else's copy is read-only and follows along.
 *
 * Without the live connection the document still opens and saves. The server then refuses a save made to an outdated
 * copy, and `conflict` is set: nothing typed is ever dropped without asking.
 */
export function useDocumentSession() {
  const auth = useAuthStore()

  // ── The document ──
  /** As the server last answered it; null for a new one that was never saved. */
  const stored = shallowRef<DocumentDetails | null>(null)
  const title = ref('')
  const content = ref('')
  /** Counts the user's own changes, so typing during a save still counts as unsaved. */
  const revision = ref(0)
  const savedRevision = ref(0)
  const state = ref<'loading' | 'ready' | 'denied' | 'failed'>('loading')
  /** The user asked to save, and waits for it. Autosave runs without setting this. */
  const saving = ref(false)
  const saveError = ref<string | null>(null)
  /** Set when the user's changes can't be saved because the document moved on, or the user may only view it now. `by` is who is editing it. */
  const conflict = ref<{ by: string | null, viewOnly?: boolean } | null>(null)

  const unsaved = computed(() => revision.value !== savedRevision.value)

  // ── Who is here ──
  const editor = ref<LiveViewer | null>(null)
  const viewers = ref<LiveViewer[]>([])
  const refreshing = ref(false)

  /** Someone else who is editing. The same person may move their editing to another tab, so that doesn't lock. */
  const lockedBy = computed(() => editor.value && editor.value.userId !== auth.user?.id ? editor.value : null)
  /** The other people who have the document open, each once. */
  const others = computed(() => {
    const people = new Map(viewers.value.filter(viewer => viewer.userId !== auth.user?.id).map(viewer => [viewer.userId, viewer]))
    return [...people.values()]
  })
  const canEdit = computed(() => !stored.value || stored.value.access !== 'View')
  const editable = computed(() => canEdit.value && !lockedBy.value && !refreshing.value && !conflict.value)

  let connection: LiveConnection | null = null
  let connectionId = ''
  let sequence = 0
  /** The last save heard of on this connection: what to go back to when its editor stops. */
  let lastSaved: LiveEvents['DocumentSaved'] | null = null
  /** Events that arrive before the join is answered wait here; null once it was. */
  let waiting: (() => void)[] | null = null
  /** Whether this tab holds the document for editing. */
  let hold: 'none' | 'claiming' | 'held' = 'none'
  /** This tab stopped editing and hasn't heard back: its text is the saved one already, so there is nothing to reload. */
  let stopping = false
  let claiming: Promise<void> | null = null
  let storing: Promise<boolean> | null = null
  /** Goes up when another document opens, so answers about the old one are ignored. */
  let opened = 0

  const timers: Record<'pause' | 'atLeast' | 'idle' | 'send', ReturnType<typeof setTimeout> | undefined>
    = { pause: undefined, atLeast: undefined, idle: undefined, send: undefined }

  function stopTimer(name: keyof typeof timers) {
    clearTimeout(timers[name])
    timers[name] = undefined
  }
  function stopTimers() {
    for (const name of Object.keys(timers) as (keyof typeof timers)[])
      stopTimer(name)
  }

  function show(document: DocumentDetails) {
    stored.value = document
    title.value = document.title
    content.value = document.content
  }

  function reset() {
    opened++
    stopTimers()
    connection?.close()
    connection = null
    waiting = null
    hold = 'none'
    stopping = false
    claiming = null
    storing = null
    sequence = 0
    lastSaved = null
    editor.value = null
    viewers.value = []
    refreshing.value = false
    conflict.value = null
    saving.value = false
    saveError.value = null
    revision.value = 0
    savedRevision.value = 0
  }

  // ── Opening ──
  function openNew() {
    reset()
    stored.value = null
    title.value = ''
    content.value = ''
    state.value = 'ready'
  }

  /** `keepOnScreen` leaves the current text visible, read-only, until the new one is there. */
  async function open(id: string, keepOnScreen = false) {
    reset()
    const ticket = opened
    if (keepOnScreen)
      refreshing.value = true
    else
      state.value = 'loading'
    try {
      const document = await getDocument(id)
      if (ticket !== opened)
        return
      show(document)
      refreshing.value = false
      state.value = 'ready'
      follow(id)
    }
    catch (failure) {
      // The server answers 404 both for a missing document and for one that isn't shared with this user.
      if (ticket === opened)
        state.value = failure instanceof ApiError && [400, 403, 404].includes(failure.status) ? 'denied' : 'failed'
    }
  }

  /** Goes back to the saved text, after an editor stopped or someone renamed the document. */
  async function refresh() {
    if (!stored.value)
      return
    const ticket = opened
    const from = sequence
    refreshing.value = true
    try {
      const document = await getDocument(stored.value.id)
      if (ticket !== opened)
        return
      // Someone started editing meanwhile: their text is on its way.
      if (from !== sequence)
        raiseVersion(document.version)
      else if (!unsaved.value)
        show(document)
    }
    catch (failure) {
      // Otherwise the text stays. It may be outdated, but then saving it is refused and nothing is lost.
      if (ticket === opened && failure instanceof ApiError && [403, 404].includes(failure.status))
        state.value = 'denied'
    }
    finally {
      if (ticket === opened)
        refreshing.value = false
    }
  }

  function raiseVersion(version: number | undefined) {
    if (stored.value && (version ?? 0) > (stored.value.version ?? 0))
      stored.value = { ...stored.value, version }
  }

  // ── Following ──
  function follow(id: string) {
    const whenJoined = <T>(handle: (payload: T) => void) => (payload: T) => {
      if (waiting)
        waiting.push(() => handle(payload))
      else
        handle(payload)
    }
    waiting = []
    connection = connectToDocument(id, {
      connected: () => void join(),
      disconnected: () => {
        waiting = []
        hold = 'none'
        stopping = false
        stopTimer('send')
        stopTimer('idle')
        viewers.value = []
      },
      ViewersChanged: whenJoined((payload: LiveEvents['ViewersChanged']) => {
        viewers.value = payload.viewers
      }),
      EditorChanged: whenJoined(editorChanged),
      ContentChanged: whenJoined(contentChanged),
      DocumentSaved: whenJoined(documentSaved),
      AccessChanged: whenJoined((payload: LiveEvents['AccessChanged']) => accessChanged(payload.access)),
      AccessRemoved: () => {
        reset()
        state.value = 'denied'
      },
    })
  }

  async function join() {
    const from = connection
    if (!from)
      return
    waiting = []
    let answer: LiveDocument
    try {
      answer = await from.join()
      // A save that is under way changes the version this is compared with.
      await storing
    }
    catch {
      // The connection broke again, and joins once it is back.
      return
    }
    if (from !== connection)
      return

    connectionId = answer.connectionId
    sequence = answer.sequence
    lastSaved = null
    editor.value = answer.editor ?? null
    viewers.value = answer.viewers
    if (stored.value && stored.value.access !== answer.document.access)
      accessChanged(answer.document.access)
    if (!unsaved.value)
      show(answer.document)
    else if (lockedBy.value || answer.document.version !== stored.value?.version)
      setConflict()

    const held = waiting ?? []
    waiting = null
    held.forEach(handle => handle())
    if (unsaved.value && !conflict.value) {
      void claim()
      scheduleSave()
    }
  }

  function editorChanged(payload: LiveEvents['EditorChanged']) {
    if (payload.sequence <= sequence)
      return
    sequence = payload.sequence
    editor.value = payload.editor ?? null
    const stoppedHere = stopping
    stopping = false
    if (editor.value?.connectionId === connectionId)
      return
    if (editor.value) {
      if (hold === 'held')
        hold = 'none'
      if (unsaved.value)
        setConflict()
    }
    else if (hold === 'none' && !unsaved.value && !stoppedHere) {
      if (!showSaved())
        void refresh()
    }
  }

  function contentChanged(payload: LiveEvents['ContentChanged']) {
    if (payload.sequence <= sequence)
      return
    sequence = payload.sequence
    editor.value = payload.editor
    if (unsaved.value)
      return
    title.value = payload.title
    content.value = payload.content
  }

  function documentSaved(payload: LiveEvents['DocumentSaved']) {
    // Unsaved changes without the hold keep their old version, so the server can tell that they are outdated.
    if (unsaved.value && hold !== 'held')
      return
    const isNews = payload.version > (stored.value?.version ?? 0)
    raiseVersion(payload.version)
    lastSaved = payload
    if (isNews && !editor.value && hold === 'none')
      showSaved()
  }

  /** Puts the last saved text on screen, if it is known and still the newest. */
  function showSaved() {
    if (!stored.value || !lastSaved || lastSaved.version < (stored.value.version ?? 0))
      return false
    show({ ...stored.value, title: lastSaved.title, content: lastSaved.content, updatedAt: lastSaved.updatedAt })
    return true
  }

  function accessChanged(access: DocumentDetails['access']) {
    if (!stored.value)
      return
    stored.value = { ...stored.value, access }
    if (canEdit.value)
      return
    // The server already took the turn away.
    hold = 'none'
    stopTimers()
    if (unsaved.value)
      setConflict(true)
  }

  // ── Editing ──
  function changed() {
    revision.value++
    if (hold === 'held')
      scheduleSend()
    else
      void claim()
    scheduleSave()
    waitForIdle()
  }

  function waitForIdle() {
    stopTimer('idle')
    timers.idle = setTimeout(finish, IDLE_MS)
  }

  function setTitle(value: string) {
    title.value = value
    changed()
  }

  function setContent(html: string) {
    content.value = html
    changed()
  }

  function claim() {
    if (hold !== 'none' || !connection || waiting || !stored.value || conflict.value)
      return
    hold = 'claiming'
    claiming = askToEdit(connection).finally(() => {
      claiming = null
    })
    return claiming
  }

  async function askToEdit(from: LiveConnection) {
    try {
      await storing
      const answer = await from.startEditing(stored.value?.version ?? 0)
      if (from !== connection || hold !== 'claiming')
        return
      if (answer.started) {
        hold = 'held'
        sendNow()
        // After a reconnect the last keystroke can be long ago.
        waitForIdle()
        return
      }
      hold = 'none'
      editor.value = answer.editor ?? null
      setConflict()
    }
    catch {
      // The connection broke. Saving still works, and joining again claims the document.
      if (from === connection && hold === 'claiming')
        hold = 'none'
    }
  }

  function scheduleSend() {
    timers.send ??= setTimeout(sendNow, SEND_EVERY_MS)
  }

  function sendNow() {
    stopTimer('send')
    // Losing the hold is announced by EditorChanged, and a lost connection by `disconnected`.
    if (hold === 'held')
      connection?.sendChange(title.value, content.value).catch(() => {})
  }

  /** Typing stopped a while ago: let someone else edit. */
  async function finish() {
    stopTimer('idle')
    if (hold !== 'held')
      return
    await saveQuietly()
    if (hold !== 'held')
      return
    // Not stored, or typing went on: try again later, so the document isn't held forever.
    if (unsaved.value) {
      waitForIdle()
      return
    }
    stopTimer('send')
    hold = 'none'
    stopping = true
    connection?.stopEditing().catch(() => {})
  }

  function setConflict(viewOnly = false) {
    stopTimers()
    if (hold === 'held')
      connection?.stopEditing().catch(() => {})
    hold = 'none'
    conflict.value = { by: lockedBy.value?.fullName ?? null, ...(viewOnly && { viewOnly }) }
    saveError.value = null
  }

  // ── Saving ──
  function scheduleSave() {
    if (conflict.value)
      return
    stopTimer('pause')
    timers.pause = setTimeout(saveQuietly, SAVE_PAUSE_MS)
    timers.atLeast ??= setTimeout(saveQuietly, SAVE_AT_LEAST_MS)
  }

  /** Saves because the user asked for it, so the page shows that it is busy. */
  async function save(): Promise<boolean> {
    const ticket = opened
    saving.value = true
    try {
      return await saveQuietly()
    }
    finally {
      if (ticket === opened)
        saving.value = false
    }
  }

  /** Saves the title and text in the background. Answers whether everything on screen is now stored. */
  async function saveQuietly(): Promise<boolean> {
    stopTimer('pause')
    stopTimer('atLeast')
    while (storing)
      await storing
    if (stored.value && !unsaved.value)
      return true
    if (!canEdit.value || conflict.value || state.value !== 'ready')
      return false
    const current = store()
    storing = current
    try {
      return await current
    }
    finally {
      if (storing === current)
        storing = null
    }
  }

  async function store(): Promise<boolean> {
    const ticket = opened
    // Claiming compares versions, so it must not cross a save.
    if (claiming)
      await claiming
    if (ticket !== opened || conflict.value)
      return false

    const isNew = !stored.value
    const sent = { revision: revision.value, title: title.value }
    try {
      const document = stored.value
        ? await saveDocument(stored.value.id, sent.title, content.value, stored.value.version)
        : await createDocument(sent.title, content.value)
      if (ticket !== opened)
        return false
      stored.value = document
      savedRevision.value = sent.revision
      saveError.value = null
      // A blank title gets its default from the server; keep what the user typed meanwhile.
      if (title.value === sent.title)
        title.value = document.title
      if (isNew)
        follow(document.id)
      return !unsaved.value
    }
    catch (failure) {
      if (ticket !== opened)
        return false
      if (failure instanceof ApiError && failure.status === 409)
        setConflict()
      else if (!conflict.value)
        saveError.value = failure instanceof ApiError ? failure.message : 'Something went wrong. Please try again.'
      return false
    }
  }

  // ── After a conflict ──
  /** Drops the user's unsaved changes and shows the document as it is now. */
  function showLatest() {
    return stored.value ? open(stored.value.id, true) : Promise.resolve()
  }

  /** Stores the user's version as a new document of their own, and answers it. */
  async function keepAsCopy(): Promise<DocumentDetails | null> {
    saving.value = true
    saveError.value = null
    try {
      const copy = await createDocument(title.value.slice(0, TITLE_MAX_LENGTH - COPY_SUFFIX.length) + COPY_SUFFIX, content.value)
      savedRevision.value = revision.value
      return copy
    }
    catch (failure) {
      saveError.value = failure instanceof ApiError ? failure.message : 'Something went wrong. Please try again.'
      return null
    }
    finally {
      saving.value = false
    }
  }

  onScopeDispose(reset)

  return {
    stored, title, content, state, saving, saveError, conflict, unsaved,
    lockedBy, others, canEdit, editable,
    open, openNew, setTitle, setContent, save, saveQuietly, showLatest, keepAsCopy,
  }
}
