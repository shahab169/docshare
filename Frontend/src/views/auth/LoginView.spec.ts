import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { ApiError } from '@/api/errors'
import { signIn } from '@/services/auth'
import LoginView from './LoginView.vue'

vi.mock('@/services/auth')

async function mountLogin(path = '/login') {
  const empty = { template: '<div />' }
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/login', name: 'login', component: empty },
      { path: '/register', name: 'register', component: empty },
      { path: '/:rest(.*)*', component: empty },
    ],
  })
  await router.push(path)
  return { router, view: mount(LoginView, { global: { plugins: [router] } }) }
}

describe('LoginView', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    vi.mocked(signIn).mockReset().mockResolvedValue({ token: 't', expiresAt: '', user: { id: '1', fullName: 'Ava', email: 'ava@example.com' } })
  })

  it('asks for both fields before calling the server', async () => {
    const { view } = await mountLogin()
    await view.find('form').trigger('submit')
    expect(view.text()).toContain('Enter your email.')
    expect(view.text()).toContain('Enter your password.')
    expect(signIn).not.toHaveBeenCalled()
  })

  it('signs in and returns to the page that was asked for', async () => {
    const { view, router } = await mountLogin('/login?redirect=/documents/7')
    await view.find('#email').setValue('ava@example.com')
    await view.find('#password').setValue('secret')
    await view.find('form').trigger('submit')
    await flushPromises()
    expect(signIn).toHaveBeenCalledWith('ava@example.com', 'secret')
    expect(router.currentRoute.value.fullPath).toBe('/documents/7')
  })

  it('shows a refusal and clears the password', async () => {
    vi.mocked(signIn).mockRejectedValue(new ApiError(401, 'x', 'Email or password is incorrect.'))
    const { view } = await mountLogin()
    await view.find('#email').setValue('ava@example.com')
    await view.find('#password').setValue('wrong')
    await view.find('form').trigger('submit')
    await flushPromises()
    expect(view.text()).toContain('Email or password is incorrect.')
    expect((view.find('#password').element as HTMLInputElement).value).toBe('')
  })
})
