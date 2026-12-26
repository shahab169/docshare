<script setup lang="ts" generic="T">
import type { VNode } from 'vue'
import type { DataColumn } from './columns'
import type { ListState } from '@/api/pagination'
import type { PaginatedResponse, SortMode } from '@/api/types'
import { useLocalStorage } from '@vueuse/core'
import { computed, onMounted, ref } from 'vue'
import EmptyState from '@/components/feedback/EmptyState.vue'
import ServerErrorState from '@/components/feedback/ServerErrorState.vue'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { useListPage } from '@/composables/useListPage'
import { useTableStorage } from '@/composables/useTableStorage'
import { DEFAULT_PAGE_SIZES, listConfig } from '@/lib/listQuery'
import ColumnsMenu from './ColumnsMenu.vue'
import DataPagination from './DataPagination.vue'
import DataTable from './DataTable.vue'
import SearchInput from './SearchInput.vue'

/**
 * A paged list in a Card: search, the table, and pagination. Search, sort and page live in the URL; on every
 * change the table calls `fetch` with them. Columns are `<TableColumn>` and `<TableActions>` in the default slot.
 *
 *   <ListTable label="Documents" :noun="['document', 'documents']" :fetch="listMyDocuments" default-sort="updated">
 *     <TableColumn field="title" label="Name" sortable />
 *     <TableActions v-slot="{ row }">…</TableActions>
 *   </ListTable>
 */
const props = withDefaults(defineProps<{
  /** What the list shows, for headings and screen readers ("My documents"). */
  label: string
  /** What a row is, singular and plural. */
  noun: [string, string]
  fetch: (state: ListState<any, any>) => Promise<PaginatedResponse<T>>
  /** The sort with nothing chosen; need not be a column. */
  defaultSort?: string
  /** The direction of the default sort. */
  defaultDir?: SortMode
  searchPlaceholder?: string
  /** Names the table in local storage, for its page size and columns; without it nothing is remembered. */
  storageKey?: string
  pageSizes?: readonly number[]
  rowKey?: string
}>(), {
  defaultSort: 'name',
  defaultDir: 'asc',
  searchPlaceholder: 'Search',
  storageKey: undefined,
  pageSizes: () => DEFAULT_PAGE_SIZES,
  rowKey: 'id',
})

defineSlots<{
  default?: () => VNode[]
  'mobile'?: (props: { row: T }) => unknown
  'empty'?: (props: { filtered: boolean, search: string, clearFilters: () => void }) => unknown
  'toolbar-end'?: () => unknown
}>()

const storageKeyFor = props.storageKey ? useTableStorage(props.storageKey) : null
const storedSize = storageKeyFor ? useLocalStorage(storageKeyFor('pageSize'), 0) : ref(0)

const table = ref<{ columns: DataColumn[], visibility: Record<string, boolean>, menu: { options: { key: string, label: string }[], defaults: Record<string, boolean>, fixed: string[] } } | null>(null)

const config = computed(() => listConfig({
  sorts: (table.value?.columns ?? []).filter(column => column.sort).map(column => ({ key: column.sort!, firstDir: column.firstDir })),
  defaultSort: props.defaultSort,
  defaultDir: props.defaultDir,
  pageSizes: props.pageSizes,
  size: storedSize.value || undefined,
}))

const list = useListPage<T>(() => config.value, state => props.fetch(state), storageKeyFor?.('page'))
const { state, searchText, items, totalItems, totalPages, hasFilters, loading, loaded, error } = list

// The columns register while the table first renders, so the URL is read and the first page loaded after that.
onMounted(list.start)

function setSize(size: number) {
  if (storageKeyFor)
    storedSize.value = size
  list.update({ size })
}

const columnsMenu = computed(() => table.value?.menu)
const columnsVisibility = computed({
  get: () => table.value?.visibility ?? {},
  set: (value) => {
    if (table.value)
      table.value.visibility = value
  },
})

defineExpose({ reload: list.reload, items })
</script>

<template>
  <Card :aria-label="`${label} list`">
    <div class="flex flex-wrap items-center justify-between gap-2 border-b border-line-soft px-4 py-3">
      <div class="flex flex-wrap items-center gap-2">
        <SearchInput v-model="searchText" :label="`Search ${label.toLowerCase()}`" :placeholder="searchPlaceholder" data-test="search" />
        <button
          v-if="hasFilters"
          type="button"
          class="h-9 px-1.5 text-[13px] font-medium text-muted-foreground underline underline-offset-3 hover:text-foreground"
          data-test="clear-filters"
          @click="list.clearFilters"
        >
          Clear search
        </button>
      </div>
      <div v-if="$slots['toolbar-end'] || columnsMenu?.options.length" class="flex items-center gap-2">
        <slot name="toolbar-end" />
        <ColumnsMenu v-if="columnsMenu?.options.length" v-model="columnsVisibility" v-bind="columnsMenu" />
      </div>
    </div>

    <ServerErrorState v-if="error" :title="`Couldn't load ${noun[1]}. ${error}`" class="m-4" @retry="list.reload" />

    <DataTable
      v-if="!error"
      ref="table"
      :label="label"
      :rows="items"
      :row-key="rowKey"
      :loading="loading"
      :loaded="loaded"
      :sort="state.sort"
      :dir="state.dir"
      :columns-key="storageKeyFor?.('columns')"
      @sort="list.sortBy"
    >
      <slot />
      <template v-if="$slots.mobile" #mobile="{ row }">
        <slot name="mobile" :row="row" />
      </template>
      <template #empty>
        <template v-if="!error">
          <slot name="empty" :filtered="hasFilters" :search="state.search" :clear-filters="list.clearFilters">
            <EmptyState v-if="hasFilters" :title="`No ${noun[0]} matches this search`">
              <Button variant="outline" @click="list.clearFilters">
                Clear search
              </Button>
            </EmptyState>
            <EmptyState v-else :title="`No ${noun[1]} yet`" />
          </slot>
        </template>
      </template>
    </DataTable>

    <DataPagination
      v-if="!error && loaded && totalItems > 0"
      :page="state.page"
      :total-pages="totalPages"
      :total-items="totalItems"
      :page-count="items.length"
      :size="state.size"
      :sizes="pageSizes"
      :noun="noun"
      @update:page="page => list.update({ page })"
      @update:size="setSize"
    />
  </Card>
</template>
