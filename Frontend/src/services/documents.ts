import type { ListState } from '@/api/pagination'
import type { PaginatedResponse } from '@/api/types'
import type { User } from './auth'
import { api } from '@/api/http'
import { toPaginationRequest } from '@/api/pagination'

/** `DocumentListItemDto` on the server. */
export interface DocumentListItem {
  id: string
  title: string
  owner: User
  sharedWithCount: number
  createdAt: string
  /** The last change, or when it was created if it was never changed. */
  updatedAt: string
}

/** What the signed-in user may do with a document. */
export type DocumentAccess = 'Owner' | 'Edit' | 'View'

/** `DocumentDetailsDto` on the server. */
export interface DocumentDetails {
  id: string
  title: string
  /** HTML, already cleaned by the server. */
  content: string
  owner: User
  access: DocumentAccess
  /** Goes up with every save or rename. */
  version?: number
  createdAt: string
  updatedAt: string
}

/** Called Editor and Viewer on screen. */
export type SharePermission = 'Edit' | 'View'

/** `DocumentShareDto` on the server. */
export interface DocumentShare {
  user: User
  permission: SharePermission
  sharedAt: string
}

type DocumentSort = 'updated' | 'title'
export type DocumentListState = ListState<Record<string, never>, DocumentSort>

// The server orders by the last change when it gets no column.
const sortColumns = { updated: '', title: 'title' } as const

export function listMyDocuments(state: DocumentListState) {
  return api.post<PaginatedResponse<DocumentListItem>>('/api/documents/list', toPaginationRequest(state, sortColumns))
}

export function listSharedDocuments(state: DocumentListState) {
  return api.post<PaginatedResponse<DocumentListItem>>('/api/documents/shared/list', toPaginationRequest(state, sortColumns))
}

export function getDocument(id: string) {
  return api.get<DocumentDetails>(`/api/documents/${id}`)
}

export function createDocument(title: string, content: string) {
  return api.post<DocumentDetails>('/api/documents', { title, content }, { toasts: false })
}

/** `baseVersion` is the version the changes were made to: a 409 means it is outdated, or someone else is editing. */
export function saveDocument(id: string, title: string, content: string, baseVersion?: number) {
  return api.put<DocumentDetails>(`/api/documents/${id}`, { title, content, baseVersion }, { toasts: false })
}

export function renameDocument(id: string, title: string) {
  return api.put<DocumentDetails>(`/api/documents/${id}/title`, { title })
}

/** Turns a .txt or .md file into a new document. A refused file is a field error on `file`. */
export function uploadDocument(file: File) {
  const form = new FormData()
  form.append('file', file)
  return api.post<DocumentDetails>('/api/documents/upload', form, { headers: { 'Content-Type': 'multipart/form-data' } })
}

/** `ShareLookupItem` on the server: a person the document can be shared with. */
export interface PersonLookupItem extends User {
  hasAccess: boolean
}

/** Everyone but the owner, by name; `searchTerm` matches part of a name or email. */
export function lookupPeople(documentId: string, searchTerm: string, pageNumber: number, pageSize: number) {
  return api.post<PaginatedResponse<PersonLookupItem>>(`/api/documents/${documentId}/shares/lookup`, { searchTerm: searchTerm.trim(), pageNumber, pageSize }, { toasts: false })
}

export function listShares(documentId: string) {
  return api.get<DocumentShare[]>(`/api/documents/${documentId}/shares`)
}

/** Gives the person with this email edit access. Answers everyone the document is shared with. */
export function shareDocument(documentId: string, email: string, permission: SharePermission) {
  return api.post<DocumentShare[]>(`/api/documents/${documentId}/shares`, { email: email.trim(), permission })
}

/** Makes someone who has access an editor or a viewer. Answers everyone who has access. */
export function changeShare(documentId: string, userId: string, permission: SharePermission) {
  return api.put<DocumentShare[]>(`/api/documents/${documentId}/shares/${userId}`, { permission })
}

export function unshareDocument(documentId: string, userId: string) {
  return api.delete<DocumentShare[]>(`/api/documents/${documentId}/shares/${userId}`)
}
