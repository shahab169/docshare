import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h, ref } from 'vue'
import { createMemoryHistory, createRouter } from 'vue-router'
import { ApiError } from '@/api/errors'
import { TooltipProvider } from '@/components/ui/tooltip'
import { forgetLastPages } from '@/composables/useListPage'
import { useAuthStore } from '@/stores/auth'
import DataPagination from './DataPagination.vue'
import ListTable from './ListTable.vue'
import TableActions from './TableActions.vue'
import TableColumn from './TableColumn.vue'

interface Thing { id: string, name: string, kind: string }

const fetch = vi.fn()

function things(page: number, count = 2): Thing[] {
  return Array.from({ length: count }, (_, index) => ({ id: `${page}-${index}`, name: `Thing ${page}.${index}`, kind: 'A' }))
}
function pageOf(items: Thing[], totalItems = 30) {
  return { items, totalItems, totalPages: Math.ceil(totalItems / 10), pageNumber: 1, pageSize: 10 }
}

const table = ref<{ reload: () => Promise<void> } | null>(null)

const Page = defineComponent(() => () => h(TooltipProvider, () => h(ListTable<Thing>, {
  'ref': table,
  'label': 'Things',
  'noun': ['thing', 'things'],
  'fetch': fetch,
  'defaultSort': 'created',
  'storageKey': 'things',
}, {
  'default': () => [
    h(TableActions, null, { default: ({ row }: { row: Thing }) => h('button', { 'data-test': 'open' }, `Open ${row.name}`) }),
    h(TableColumn, { field: 'name', label: 'Name', sortable: true }),
    h(TableColumn, { 'field': 'kind', 'label': 'Kind', 'sortable': '', 'first-dir': 'desc' }),
  ],
})))

async function mountAt(path = '/things') {
  const router = createRouter({ history: createMemoryHistory(), routes: [{ path: '/things', component: Page }] })
  await router.push(path)
  await router.isReady()
  const view = mount({ render: () => h(Page) }, { global: { plugins: [router] } })
  await flushPromises()
  return { view, router }
}

const lastRequest = () => fetch.mock.calls.at(-1)![0]

describe('ListTable', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    useAuthStore().user = { id: 'me', fullName: 'A B', email: 'a@b.c' }
    forgetLastPages()
    fetch.mockReset()
    fetch.mockImplementation(async (state: { page: number }) => pageOf(things(state.page)))
  })
  afterEach(() => localStorage.clear())

  it('asks for the first page once, with the defaults', async () => {
    await mountAt()
    expect(fetch).toHaveBeenCalledTimes(1)
    expect(lastRequest()).toEqual({ search: '', filters: {}, sort: 'created', dir: 'asc', page: 1, size: 10 })
  })

  it('reads the request from the URL, accepting only column sorts', async () => {
    await mountAt('/things?q=x&sort=kind&dir=desc&page=2')
    expect(lastRequest()).toEqual({ search: 'x', filters: {}, sort: 'kind', dir: 'desc', page: 2, size: 10 })

    await mountAt('/things?sort=secret')
    expect(lastRequest()).toMatchObject({ sort: 'created' })
  })

  it('sorts from a header, starting in the direction the column asks for', async () => {
    const { view, router } = await mountAt()
    await view.find('[data-test="sort-kind"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toMatchObject({ sort: 'kind', dir: 'desc' })
    expect(lastRequest()).toMatchObject({ sort: 'kind', dir: 'desc', page: 1 })
  })

  it('pages from the footer', async () => {
    const { view } = await mountAt()
    await view.find('[aria-label="Page 2"]').trigger('click')
    await flushPromises()
    expect(lastRequest()).toMatchObject({ page: 2 })
  })

  it('puts the actions column last', async () => {
    const { view } = await mountAt()
    expect(view.findAll('th').map(cell => cell.text())).toEqual(['Name', 'Kind', 'Actions'])
    expect(view.find('[data-test="row"] td:last-child').text()).toBe('Open Thing 1.0')
  })

  it('shows the error with a way to try again, and reloads when asked', async () => {
    fetch.mockRejectedValueOnce(new ApiError(500, 'Error', 'Server down', [{ message: 'Server down', showToast: false } as never], false))
    const { view } = await mountAt()
    expect(view.text()).toContain('Couldn\'t load things. Server down')
    expect(view.find('th').exists()).toBe(false)

    await view.find('[data-test="retry"]').trigger('click')
    await flushPromises()
    expect(view.findAll('[data-test="row"]')).toHaveLength(2)

    await table.value!.reload()
    expect(fetch).toHaveBeenCalledTimes(3)
  })

  describe('page size', () => {
    it('remembers the chosen size for this user and uses it next time', async () => {
      const { view, router } = await mountAt()
      view.findComponent(DataPagination).vm.$emit('update:size', 25)
      await flushPromises()
      expect(lastRequest()).toMatchObject({ size: 25 })
      expect(router.currentRoute.value.query.size).toBeUndefined()
      expect(localStorage.getItem('teamdocs.me.things.pageSize')).toBe('25')

      await mountAt()
      expect(lastRequest()).toMatchObject({ size: 25 })
    })

    it('lets a size in the URL win over the remembered one', async () => {
      localStorage.setItem('teamdocs.me.things.pageSize', '25')
      await mountAt('/things?size=50')
      expect(lastRequest()).toMatchObject({ size: 50 })
    })

    it('keeps each user\'s size apart', async () => {
      localStorage.setItem('teamdocs.someone-else.things.pageSize', '50')
      await mountAt()
      expect(lastRequest()).toMatchObject({ size: 10 })
    })
  })

  it('shows changes from others without a visible reload, and keeps the rows when that fails', async () => {
    const { view } = await mountAt()
    let answer!: (page: unknown) => void
    fetch.mockReturnValueOnce(new Promise(resolve => answer = resolve))
    window.dispatchEvent(new Event('focus'))
    await flushPromises()
    expect(view.find('[aria-busy="true"]').exists()).toBe(false)
    answer(pageOf(things(7)))
    await flushPromises()
    expect(view.text()).toContain('Thing 7.0')

    fetch.mockRejectedValueOnce(new ApiError(0, 'Network error', 'x'))
    window.dispatchEvent(new Event('focus'))
    await flushPromises()
    expect(view.text()).toContain('Thing 7.0')
  })

  it('shows the last rows at once when the user comes back to the list', async () => {
    const first = await mountAt('/things?page=3')
    first.view.unmount()
    fetch.mockReturnValueOnce(new Promise(() => {}))
    const { view } = await mountAt('/things?page=3')
    expect(view.text()).toContain('Thing 3.0')
    expect(view.find('[aria-busy="true"]').exists()).toBe(false)
  })
})
