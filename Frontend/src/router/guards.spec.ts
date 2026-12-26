import { describe, expect, it } from 'vitest'
import { decideNavigation, safeRedirect } from './guards'

const page = (fullPath: string, meta = {}) => ({ fullPath, meta, matched: [{ meta }] }) as never

describe('decideNavigation', () => {
  it('sends a signed-out visitor to sign in, and remembers where they were going', () => {
    expect(decideNavigation(page('/documents/1', { requiresAuth: true }), false)).toEqual({ name: 'login', query: { redirect: '/documents/1' } })
    expect(decideNavigation(page('/documents', { requiresAuth: true }), false)).toEqual({ name: 'login', query: {} })
  })

  it('keeps signed-in people out of the sign-in pages', () => {
    expect(decideNavigation(page('/login', { guestOnly: true }), true)).toBe('/documents')
    expect(decideNavigation(page('/login', { guestOnly: true }), false)).toBe(true)
    expect(decideNavigation(page('/documents', { requiresAuth: true }), true)).toBe(true)
  })
})

describe('safeRedirect', () => {
  it('accepts only paths inside the app', () => {
    expect(safeRedirect('/documents/1')).toBe('/documents/1')
    for (const bad of ['//evil.example', 'https://evil.example', '/\\evil.example', undefined])
      expect(safeRedirect(bad)).toBeNull()
  })
})
