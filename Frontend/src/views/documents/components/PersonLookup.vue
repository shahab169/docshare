<script setup lang="ts">
import type { PaginatedResponse } from '@/api/types'
import type { User } from '@/services/auth'
import type { PersonLookupItem, SharePermission } from '@/services/documents'
import { LoaderCircle } from '@lucide/vue'
import { computed, onScopeDispose, ref, watch } from 'vue'
import DataPagination from '@/components/data/DataPagination.vue'
import SearchInput from '@/components/data/SearchInput.vue'
import UserIdentity from '@/components/display/UserIdentity.vue'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { lookupPeople } from '@/services/documents'
import RoleSelect from './RoleSelect.vue'

/** Finds people by name or email once the user types: a paged list, with a Share button for those who don't have access yet. */
const props = defineProps<{
  documentId: string
  /** The ids of those who have access. Until it is known, the server's answer counts. */
  withAccess: Set<string> | null
  /** Who the document is being shared with right now. */
  sharing: string | null
}>()
const emit = defineEmits<{ share: [user: User, permission: SharePermission] }>()

const PAGE_SIZE = 5
const PAUSE_MS = 300

const search = ref('')
const role = ref<SharePermission>('Edit')
const searching = computed(() => search.value.trim() !== '')
const result = ref<PaginatedResponse<PersonLookupItem> | null>(null)
const loading = ref(false)
const failed = ref(false)

let timer: ReturnType<typeof setTimeout> | undefined
/** Only the answer to the latest request counts. */
let latest = 0

async function load(page: number) {
  clearTimeout(timer)
  const ticket = ++latest
  loading.value = true
  failed.value = false
  try {
    const answer = await lookupPeople(props.documentId, search.value, page, PAGE_SIZE)
    if (ticket === latest)
      result.value = answer
  }
  catch {
    if (ticket === latest) {
      result.value = null
      failed.value = true
    }
  }
  finally {
    if (ticket === latest)
      loading.value = false
  }
}

watch(() => search.value.trim(), (text) => {
  clearTimeout(timer)
  if (!text) {
    latest++
    result.value = null
    failed.value = false
    loading.value = false
    return
  }
  timer = setTimeout(load, PAUSE_MS, 1)
})
onScopeDispose(() => {
  clearTimeout(timer)
  latest++
})

function hasAccess(person: PersonLookupItem) {
  return props.withAccess ? props.withAccess.has(person.id) : person.hasAccess
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-2">
    <div class="flex items-center gap-2">
      <SearchInput v-model="search" label="Search people" placeholder="Search by name or email" class="min-w-0 flex-1 sm:w-auto" data-test="person-search" />
      <span class="text-[13px] text-muted-foreground">as</span>
      <RoleSelect v-model="role" label="Role for new people" />
    </div>
    <div v-if="searching" class="overflow-hidden rounded-lg border" :aria-busy="loading">
      <ul v-if="result?.items.length" :class="['flex max-h-[34vh] flex-col divide-y overflow-y-auto', loading && 'opacity-60 transition-opacity delay-500']" aria-label="People">
        <li v-for="person in result.items" :key="person.id" class="flex min-h-[52px] items-center justify-between gap-3 px-3 py-1.5" data-test="person">
          <UserIdentity :name="person.fullName" :first-name="person.fullName" :email="person.email" />
          <Badge v-if="hasAccess(person)" variant="secondary">
            Has access
          </Badge>
          <Button
            v-else
            size="sm"
            :disabled="sharing !== null"
            :aria-label="`Share with ${person.fullName}`"
            data-test="share"
            @click="emit('share', person, role)"
          >
            <LoaderCircle v-if="sharing === person.id" class="animate-spin" aria-hidden="true" />
            Share
          </Button>
        </li>
      </ul>
      <div v-else class="flex min-h-[52px] items-center gap-2 px-3 text-sm text-muted-foreground" role="status" data-test="person-status">
        <template v-if="failed">
          Couldn't load the people.
          <Button variant="outline" size="sm" class="ml-auto" @click="load(1)">
            Try again
          </Button>
        </template>
        <template v-else-if="result">
          No people found.
        </template>
        <template v-else>
          <LoaderCircle class="size-4 animate-spin" aria-hidden="true" />Searching…
        </template>
      </div>
      <DataPagination
        v-if="result && result.totalPages > 1"
        :page="result.pageNumber"
        :total-pages="result.totalPages"
        :total-items="result.totalItems"
        :page-count="result.items.length"
        :size="PAGE_SIZE"
        :noun="['person', 'people']"
        @update:page="load"
      />
    </div>
  </div>
</template>
