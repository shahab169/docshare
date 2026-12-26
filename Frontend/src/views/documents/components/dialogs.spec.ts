import type { User } from '@/services/auth'
import type { DocumentShare } from '@/services/documents'
import { DOMWrapper, flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/errors'
import FileField from '@/components/form/FileField.vue'
import { changeShare, listShares, lookupPeople, shareDocument, unshareDocument, uploadDocument } from '@/services/documents'
import { useAuthStore } from '@/stores/auth'
import ShareDialog from './ShareDialog.vue'
import UploadDialog from './UploadDialog.vue'

vi.mock('@/services/documents')

const body = new DOMWrapper(document.body)
const fieldError = (key: string, message: string) => new ApiError(400, 'x', message, [{ key, message }])

describe('ShareDialog', () => {
  const ben: DocumentShare = { user: { id: 'ben', fullName: 'Ben Carter', email: 'ben@example.com' }, permission: 'Edit', sharedAt: '' }

  const chloe = { id: 'chloe', fullName: 'Chloe Reed', email: 'chloe@example.com' }
  const page = (people: User[], change = {}) =>
    ({ items: people.map(person => ({ ...person, hasAccess: false })), totalItems: people.length, pageNumber: 1, pageSize: 5, totalPages: 1, ...change })
  const rows = () => body.findAll('[data-test="person"]')

  beforeEach(async () => {
    setActivePinia(createPinia())
    useAuthStore().user = { id: 'ava', fullName: 'Ava Stone', email: 'ava@example.com' }
    vi.mocked(listShares).mockReset().mockResolvedValue([])
    vi.mocked(shareDocument).mockReset().mockResolvedValue([ben])
    vi.mocked(unshareDocument).mockReset().mockResolvedValue([])
    vi.mocked(lookupPeople).mockReset().mockResolvedValue(page([ben.user, chloe]))
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] })
  })
  afterEach(() => {
    vi.useRealTimers()
  })

  async function open() {
    const view = mount(ShareDialog, { props: { document: { id: '1', title: 'Plan' } }, attachTo: document.body })
    await flushPromises()
    return view
  }

  async function search(text: string) {
    await body.find('[data-test="person-search"]').setValue(text)
    await vi.advanceTimersByTimeAsync(300)
    await flushPromises()
  }

  it('shares from a row, and hides the button of people who have access', async () => {
    const view = await open()
    expect(lookupPeople).not.toHaveBeenCalled()
    expect(rows()).toHaveLength(0)
    await search('e')
    expect(rows().map(row => row.text())).toEqual([expect.stringContaining('Ben Carter'), expect.stringContaining('Chloe Reed')])
    await rows()[0]!.find('[data-test="share"]').trigger('click')
    await flushPromises()
    expect(vi.mocked(shareDocument).mock.calls).toEqual([['1', 'ben@example.com', 'Edit']])
    expect(rows()[0]!.find('[data-test="share"]').exists()).toBe(false)
    expect(rows()[0]!.text()).toContain('Has access')
    expect(rows()[1]!.find('[data-test="share"]').exists()).toBe(true)
    expect(body.find('[data-test="share-row"]').text()).toContain('Ben Carter')

    await body.find('[data-test="unshare"]').trigger('click')
    await flushPromises()
    expect(unshareDocument).toHaveBeenCalledWith('1', 'ben')
    expect(rows()[0]!.find('[data-test="share"]').exists()).toBe(true)
    expect(view.emitted('changed')).toHaveLength(2)
  })

  async function choose(button: string, role: string) {
    await body.find(`[aria-label^="${button}"]`).trigger('keydown', { key: 'Enter' })
    await flushPromises()
    await body.find(`[data-test="role-${role}"]`).trigger('click')
    await flushPromises()
  }

  it('shares with the chosen role, and changes the role of someone who has access', async () => {
    vi.mocked(shareDocument).mockResolvedValue([{ ...ben, permission: 'View' }])
    vi.mocked(changeShare).mockReset().mockResolvedValue([ben])
    await open()
    await choose('Role for new people', 'View')
    await search('ben')
    await rows()[0]!.find('[data-test="share"]').trigger('click')
    await flushPromises()
    expect(shareDocument).toHaveBeenCalledWith('1', 'ben@example.com', 'View')
    const role = () => body.find('[data-test="share-row"] [data-test="role"]').text()
    expect(role()).toBe('Viewer')
    await choose('Role of Ben Carter', 'Edit')
    expect(changeShare).toHaveBeenCalledWith('1', 'ben', 'Edit')
    expect(role()).toBe('Editor')
  })

  it('searches after a pause, from the first page, without sharing', async () => {
    vi.mocked(lookupPeople).mockResolvedValue(page([ben.user], { totalItems: 7, totalPages: 2 }))
    await open()
    await search('a')
    await body.find('[aria-label="Next page"]').trigger('click')
    await flushPromises()
    await body.find('[data-test="person-search"]').setValue('b')
    await body.find('[data-test="person-search"]').setValue('ben')
    await vi.advanceTimersByTimeAsync(300)
    expect(vi.mocked(lookupPeople).mock.calls).toEqual([['1', 'a', 1, 5], ['1', 'a', 2, 5], ['1', 'ben', 1, 5]])
    expect(shareDocument).not.toHaveBeenCalled()

    await search('')
    expect(rows()).toHaveLength(0)
    expect(lookupPeople).toHaveBeenCalledTimes(3)
  })

  it('says when no one matches, and when the list fails', async () => {
    vi.mocked(lookupPeople).mockRejectedValueOnce(new ApiError(500, 'Error', 'x')).mockResolvedValueOnce(page([]))
    await open()
    await search('omar')
    const status = () => body.find('[data-test="person-status"]')
    expect(status().text()).toContain('Couldn\'t load')
    await status().find('button').trigger('click')
    await flushPromises()
    expect(status().text()).toBe('No people found.')
  })
})

describe('UploadDialog', () => {
  beforeEach(() => {
    vi.mocked(uploadDocument).mockReset()
  })

  async function choose(file: File) {
    const view = mount(UploadDialog, { props: { open: true }, attachTo: document.body })
    await flushPromises()
    view.findComponent(FileField).vm.$emit('update:modelValue', file)
    await flushPromises()
    await body.find('form').trigger('submit')
    await flushPromises()
    return view
  }

  it('refuses another file type without sending it', async () => {
    await choose(new File(['a'], 'budget.xlsx'))
    expect(body.find('#upload-file-message').text()).toContain('Choose a .txt or .md file.')
    expect(uploadDocument).not.toHaveBeenCalled()
  })

  it('hands over the new document, or shows the server\'s refusal on the field', async () => {
    vi.mocked(uploadDocument).mockResolvedValueOnce({ id: '5' } as never)
    const view = await choose(new File(['a'], 'notes.md'))
    expect(view.emitted('uploaded')).toEqual([[{ id: '5' }]])
    view.unmount()

    vi.mocked(uploadDocument).mockRejectedValueOnce(fieldError('File', 'This file isn\'t readable text.'))
    await choose(new File(['a'], 'notes.txt'))
    expect(body.find('#upload-file-message').text()).toBe('This file isn\'t readable text.')
  })
})
