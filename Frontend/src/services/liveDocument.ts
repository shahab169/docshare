import type { DocumentDetails } from './documents'
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { sessionToken } from '@/api/http'

/** Someone who has a document open. Two tabs of one person are two of these. */
export interface LiveViewer {
  connectionId: string
  userId: string
  fullName: string
}

/** What joining a document answers. `document` includes what its editor typed but hasn't saved yet. */
export interface LiveDocument {
  connectionId: string
  document: DocumentDetails
  editor?: LiveViewer | null
  viewers: LiveViewer[]
  sequence: number
}

export interface LiveEvents {
  ViewersChanged: { documentId: string, viewers: LiveViewer[] }
  /** `editor` is missing when nobody edits any more. */
  EditorChanged: { documentId: string, editor?: LiveViewer | null, sequence: number }
  ContentChanged: { documentId: string, title: string, content: string, editor: LiveViewer, sequence: number }
  DocumentSaved: { documentId: string, title: string, content: string, version: number, updatedAt: string }
  /** The user's own role was changed by the owner. */
  AccessChanged: { documentId: string, access: 'Edit' | 'View' }
  AccessRemoved: { documentId: string }
}

export type LiveHandlers = { [K in keyof LiveEvents]: (payload: LiveEvents[K]) => void } & {
  /** The connection is open, for the first time or again. It has a new id, so join (again). */
  connected: () => void
  disconnected: () => void
}

export interface LiveConnection {
  join: () => Promise<LiveDocument>
  /** Not started with an `editor`: they are editing. Not started without one: `version` is outdated. */
  startEditing: (version: number) => Promise<{ started: boolean, editor?: LiveViewer | null, version: number }>
  sendChange: (title: string, content: string) => Promise<void>
  /** Save first: the server drops what isn't saved. */
  stopEditing: () => Promise<void>
  close: () => void
}

const RETRY_DELAYS_MS = [0, 2_000, 5_000]
const LAST_RETRY_DELAY_MS = 15_000
const EVENTS = ['ViewersChanged', 'EditorChanged', 'ContentChanged', 'DocumentSaved', 'AccessChanged', 'AccessRemoved'] as const

/** Follows one document through the server's hub. Keeps trying to connect until it is closed. */
export function connectToDocument(documentId: string, handlers: LiveHandlers): LiveConnection {
  const hub = new HubConnectionBuilder()
    .withUrl(`${import.meta.env.VITE_API_BASE_URL ?? ''}/documentHub`, {
      accessTokenFactory: () => sessionToken() ?? '',
      withCredentials: false,
    })
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: ({ previousRetryCount }) => RETRY_DELAYS_MS[previousRetryCount] ?? LAST_RETRY_DELAY_MS,
    })
    .configureLogging(LogLevel.Critical)
    .build()

  let closed = false
  let retry: ReturnType<typeof setTimeout> | undefined

  for (const event of EVENTS) {
    hub.on(event, (payload: never) => {
      if (!closed)
        handlers[event](payload)
    })
  }
  hub.onreconnecting(() => !closed && handlers.disconnected())
  hub.onreconnected(() => !closed && handlers.connected())

  // Automatic reconnect only covers a connection that was open before.
  async function start() {
    try {
      await hub.start()
    }
    catch {
      if (!closed)
        retry = setTimeout(start, LAST_RETRY_DELAY_MS)
      return
    }
    if (closed)
      void hub.stop()
    else
      handlers.connected()
  }
  void start()

  return {
    join: () => hub.invoke('JoinDocument', documentId),
    startEditing: version => hub.invoke('StartEditing', documentId, version),
    sendChange: (title, content) => hub.invoke('SendChange', documentId, { title, content }),
    stopEditing: () => hub.invoke('StopEditing', documentId),
    close: () => {
      closed = true
      clearTimeout(retry)
      if (hub.state !== HubConnectionState.Connecting)
        void hub.stop()
    },
  }
}
