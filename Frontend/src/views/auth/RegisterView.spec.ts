import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { ApiError } from '@/api/errors'
import { register } from '@/services/auth'
import RegisterView from './RegisterView.vue'

vi.mock('@/services/auth')

async function mountFilled(password = 'long-enough') {
  const empty = { template: '<div />' }
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/register', component: empty }, { path: '/login', name: 'login', component: empty }, { path: '/documents', component: empty }],
  })
  await router.push('/register')
  const view = mount(RegisterView, { global: { plugins: [router] } })
  await view.find('#full-name').setValue('Test Person')
  await view.find('#email').setValue('test@example.com')
  await view.find('#password').setValue(password)
  const submit = async () => {
    await view.find('form').trigger('submit')
    await flushPromises()
  }
  return { view, router, submit }
}

describe('RegisterView', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    vi.mocked(register).mockReset().mockResolvedValue({ token: 't', expiresAt: '', user: { id: '1', fullName: 'Test Person', email: 'test@example.com' } })
  })

  it('refuses a short password before calling the server', async () => {
    const { view, submit } = await mountFilled('short')
    await submit()
    expect(view.find('#password-message').text()).toBe('Use at least 8 characters.')
    expect(register).not.toHaveBeenCalled()
  })

  it('creates the account and opens the documents', async () => {
    const { router, submit } = await mountFilled()
    await submit()
    expect(register).toHaveBeenCalledWith('Test Person', 'test@example.com', 'long-enough')
    expect(router.currentRoute.value.path).toBe('/documents')
  })

  it('shows a taken email on its field, and can still send the form again', async () => {
    const message = 'An account with this email already exists.'
    vi.mocked(register).mockRejectedValueOnce(new ApiError(400, 'x', message, [{ key: 'Email', message }]))
    const { view, submit } = await mountFilled()
    await submit()
    expect(view.find('#email-message').text()).toBe(message)
    await submit()
    expect(register).toHaveBeenCalledTimes(2)
  })
})
