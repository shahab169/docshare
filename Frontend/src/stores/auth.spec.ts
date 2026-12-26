import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { signIn } from '@/services/auth'
import { useAuthStore } from './auth'

vi.mock('@/services/auth')

const user = { id: '1', fullName: 'Ava Stone', email: 'ava@example.com' }

describe('auth store', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    vi.mocked(signIn).mockResolvedValue({ token: 't', expiresAt: '', user })
  })

  it('keeps the session over a reload, until sign-out', async () => {
    await useAuthStore().login('ava@example.com', 'secret')
    setActivePinia(createPinia())
    const reloaded = useAuthStore()
    expect(reloaded.isAuthenticated).toBe(false)
    reloaded.restore()
    expect(reloaded.user).toEqual(user)

    reloaded.clear()
    reloaded.restore()
    expect(reloaded.isAuthenticated).toBe(false)
  })

  it('ignores a saved session it can\'t read', () => {
    localStorage.setItem('teamdocs.session', '{broken')
    const auth = useAuthStore()
    auth.restore()
    expect(auth.isAuthenticated).toBe(false)
  })
})
