import type { SignInResponse, User } from '@/services/auth'
import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { getCurrentUser, register as registerAccount, signIn } from '@/services/auth'

const STORAGE_KEY = 'teamdocs.session'

function readStored(): { token: string, user: User } | null {
  try {
    const session = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null')
    return session?.token && session.user ? session : null
  }
  catch {
    return null
  }
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(null)
  const user = ref<User | null>(null)

  const isAuthenticated = computed(() => Boolean(token.value && user.value))

  function start(session: SignInResponse) {
    token.value = session.token
    user.value = session.user
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ token: session.token, user: session.user }))
  }

  /** Loads a saved session at start-up. Does not call the API. */
  function restore() {
    const stored = readStored()
    token.value = stored?.token ?? null
    user.value = stored?.user ?? null
  }

  /** Signs out. The API keeps no sessions, so forgetting the token is all there is to do. */
  function clear() {
    token.value = null
    user.value = null
    localStorage.removeItem(STORAGE_KEY)
  }

  async function login(email: string, password: string) {
    start(await signIn(email, password))
  }

  async function register(fullName: string, email: string, password: string) {
    start(await registerAccount(fullName, email, password))
  }

  /** Confirms a restored session with the server. A 401 is handled by the API client's unauthorized handler. */
  async function verify() {
    if (!token.value)
      return
    try {
      await getCurrentUser()
    }
    catch {
      // Offline or a server problem: keep the session, the next call shows the error.
    }
  }

  return { token, user, isAuthenticated, restore, clear, login, register, verify }
})
