import type { ListState } from '@/api/pagination'
import type { PaginatedResponse } from '@/api/types'
import type { ListQueryConfig } from '@/lib/listQuery'
import { useDebounceFn, useEventListener, useIntervalFn } from '@vueuse/core'
import { computed, ref, shallowRef, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { pageError } from '@/lib/forms'
import { hasActiveFilters, nextSort, parseListQuery, toListQuery } from '@/lib/listQuery'

const SEARCH_DELAY_MS = 300
/** How often an open list looks for changes made by others. */
export const REFRESH_MS = 15_000
const TRY_AGAIN = 'Please try again.'

/** The last page of each list, so coming back to one shows it at once while it is refreshed. */
const lastPages = new Map<string, PaginatedResponse<unknown>>()
export const forgetLastPages = () => lastPages.clear()

type AnyListState = ListState<Record<string, unknown>, string>

/**
 * What ListTable does besides drawing: keeps search, filters, sort and page in the URL, loads the page whenever
 * they change (ignoring answers that arrive out of order), debounces the search box, and moves back to the last
 * page when a link points past it. Nothing loads until `start()`.
 * An open list also refreshes quietly: on a timer, and when the user comes back to the tab.
 */
export function useListPage<TItem>(
  config: () => ListQueryConfig<Record<string, unknown>, string>,
  fetchPage: (state: AnyListState) => Promise<PaginatedResponse<TItem>>,
  /** Names the list for {@link lastPages}; without it nothing is kept. */
  cacheKey?: string,
) {
  const route = useRoute()
  const router = useRouter()

  // ── State in the URL ──
  const state = computed(() => parseListQuery(route.query, config()))

  /** Changes the list; any change except paging itself goes back to page 1. */
  function update(change: Partial<AnyListState>) {
    const next = { ...state.value, ...change }
    if (!('page' in change))
      next.page = 1
    return router.replace({ query: toListQuery(next, config()) })
  }

  function setFilter(key: string, value: unknown) {
    return update({ filters: { ...state.value.filters, [key]: value } })
  }

  function sortBy(column: string) {
    return update(nextSort(state.value, column, config()))
  }

  // ── Search box (debounced into the URL) ──
  const searchText = ref(state.value.search)
  const applySearch = useDebounceFn((value: string) => update({ search: value }), SEARCH_DELAY_MS)
  watch(searchText, value => applySearch(value))
  // Back/forward or "Clear filters" change the URL; keep the box in step.
  watch(() => state.value.search, (value) => {
    if (value !== searchText.value.trim())
      searchText.value = value
  })

  const hasFilters = computed(() => hasActiveFilters(state.value))

  function clearFilters() {
    searchText.value = ''
    return update({ search: '', filters: {} })
  }

  // ── Loading ──
  const items = shallowRef<TItem[]>([])
  const totalItems = ref(0)
  const totalPages = ref(1)
  const loading = ref(true)
  /** True once the first page has arrived; later loads keep the old rows on screen. */
  const loaded = ref(false)
  const error = ref<string | null>(null)
  let latest = 0

  const keyOf = (request: AnyListState) => `${cacheKey} ${JSON.stringify(request)}`

  function show(page: PaginatedResponse<TItem>) {
    items.value = page.items
    totalItems.value = page.totalItems
    totalPages.value = Math.max(1, page.totalPages)
    loaded.value = true
  }

  /** `quiet` changes nothing on screen until the answer is there, and leaves it alone when that fails. */
  async function load(quiet = false) {
    const request = state.value
    const ticket = ++latest
    if (!quiet) {
      loading.value = true
      error.value = null
    }
    try {
      const page = await fetchPage(request)
      if (ticket !== latest)
        return
      show(page)
      error.value = null
      if (cacheKey)
        lastPages.set(keyOf(request), page)
      if (page.totalItems > 0 && request.page > page.totalPages)
        await update({ page: page.totalPages })
    }
    catch (failure) {
      if (ticket !== latest || quiet)
        return
      error.value = pageError(failure, TRY_AGAIN) ?? TRY_AGAIN
    }
    finally {
      if (ticket === latest)
        loading.value = false
    }
  }

  /** Shows changes without a visible reload. A list that has nothing to show yet loads normally. */
  function refresh() {
    return load(loaded.value && !error.value)
  }
  function refreshInBackground() {
    if (started && !loading.value && document.visibilityState === 'visible')
      void load(true)
  }
  useIntervalFn(refreshInBackground, REFRESH_MS)
  useEventListener(window, 'focus', refreshInBackground)

  let started = false
  function start() {
    if (started)
      return
    started = true
    const known = cacheKey && lastPages.get(keyOf(state.value))
    if (known) {
      show(known as PaginatedResponse<TItem>)
      loading.value = false
    }
    void load(!!known)
    watch(() => JSON.stringify(state.value), () => load())
  }

  return {
    state,
    update,
    setFilter,
    sortBy,
    searchText,
    hasFilters,
    clearFilters,
    items,
    totalItems,
    totalPages,
    loading,
    loaded,
    error,
    reload: refresh,
    start,
  }
}
