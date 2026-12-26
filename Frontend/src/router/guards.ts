import type { RouteLocationNormalized, RouteLocationRaw } from 'vue-router'

declare module 'vue-router' {
  interface RouteMeta {
    title?: string
    /** Breadcrumb parent, e.g. "Documents". */
    section?: string
    requiresAuth?: boolean
    /** Only for signed-out visitors (sign in, create account). */
    guestOnly?: boolean
  }
}

export const HOME_PATH = '/documents'

/**
 * Accepts only paths inside this app (`/documents?page=2`), never another site
 * (`//evil.example`, `https://…`), so a crafted sign-in link can't send people elsewhere.
 */
export function safeRedirect(value: unknown): string | null {
  if (typeof value !== 'string')
    return null
  if (!value.startsWith('/') || value.startsWith('//') || value.includes('\\'))
    return null
  return value
}

/** Where a navigation may go, given the session. `true` lets it through. */
export function decideNavigation(
  to: Pick<RouteLocationNormalized, 'meta' | 'fullPath' | 'matched'>,
  isAuthenticated: boolean,
): true | RouteLocationRaw {
  if (to.meta.guestOnly && isAuthenticated)
    return HOME_PATH

  if (to.matched.some(record => record.meta.requiresAuth) && !isAuthenticated)
    return { name: 'login', query: to.fullPath === HOME_PATH ? {} : { redirect: to.fullPath } }

  return true
}
