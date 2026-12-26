<script setup lang="ts">
import type { DocumentDetails, DocumentListItem } from '@/services/documents'
import { Ellipsis, FileText, Plus, Upload } from '@lucide/vue'
import { ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { tableColumns } from '@/components/data/columns'
import ListTable from '@/components/data/ListTable.vue'
import IconTooltip from '@/components/display/IconTooltip.vue'
import EmptyState from '@/components/feedback/EmptyState.vue'
import PageHeader from '@/components/page/PageHeader.vue'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'
import { formatEdited } from '@/lib/date'
import { listMyDocuments } from '@/services/documents'
import RenameDialog from './components/RenameDialog.vue'
import ShareDialog from './components/ShareDialog.vue'
import UploadDialog from './components/UploadDialog.vue'

const router = useRouter()
const { TableColumn, TableActions } = tableColumns<DocumentListItem>()
const table = ref<{ reload: () => Promise<void> } | null>(null)
const reload = () => table.value?.reload()

const uploadOpen = ref(false)
const renameFor = ref<DocumentListItem | null>(null)
const shareFor = ref<DocumentListItem | null>(null)

function sharedText(count: number) {
  if (count === 0)
    return 'Private'
  return `Shared with ${count} ${count === 1 ? 'person' : 'people'}`
}

function uploaded(document: DocumentDetails) {
  uploadOpen.value = false
  toast.success(`${document.title} is ready to edit`)
  return router.push({ name: 'document', params: { id: document.id } })
}

function renamed(document: DocumentDetails) {
  renameFor.value = null
  toast.success(`Renamed to ${document.title}`)
  return reload()
}
</script>

<template>
  <PageHeader title="My documents" description="Documents you own. Only you can share or rename them.">
    <template #actions>
      <Button variant="outline" data-test="open-upload" @click="uploadOpen = true">
        <Upload aria-hidden="true" />
        Upload file
      </Button>
      <Button as-child>
        <RouterLink :to="{ name: 'new-document' }" data-test="new-document">
          <Plus aria-hidden="true" />
          New document
        </RouterLink>
      </Button>
    </template>
  </PageHeader>

  <ListTable
    ref="table"
    label="My documents"
    :noun="['document', 'documents']"
    :fetch="listMyDocuments"
    default-sort="updated"
    default-dir="desc"
    storage-key="my-documents"
    search-placeholder="Search by title"
  >
    <TableColumn field="title" label="Name" sortable>
      <template #default="{ row }">
        <RouterLink :to="{ name: 'document', params: { id: row.id } }" class="flex items-center gap-2.5 font-medium underline-offset-3 hover:underline" data-test="open-document">
          <FileText class="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
          <span class="max-w-[420px] truncate">{{ row.title }}</span>
        </RouterLink>
      </template>
    </TableColumn>
    <TableColumn field="sharedWithCount" label="Access">
      <template #default="{ row }">
        <Badge :variant="row.sharedWithCount ? 'default' : 'secondary'" data-test="access">
          {{ sharedText(row.sharedWithCount) }}
        </Badge>
      </template>
    </TableColumn>
    <TableColumn field="updatedAt" label="Last edited" sortable="updated" first-dir="desc" class="whitespace-nowrap text-muted-foreground">
      <template #default="{ row }">
        {{ formatEdited(row.updatedAt) }}
      </template>
    </TableColumn>
    <TableActions>
      <template #default="{ row }">
        <DropdownMenu>
          <IconTooltip label="Actions" wrap>
            <DropdownMenuTrigger as-child>
              <Button variant="ghost" size="icon-sm" :aria-label="`Actions for ${row.title}`" data-test="row-actions">
                <Ellipsis />
              </Button>
            </DropdownMenuTrigger>
          </IconTooltip>
          <DropdownMenuContent align="end" class="min-w-[180px]">
            <DropdownMenuItem data-test="row-share" @select="shareFor = row">
              Share
            </DropdownMenuItem>
            <DropdownMenuItem data-test="row-rename" @select="renameFor = row">
              Rename
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </template>
    </TableActions>

    <template #mobile="{ row }">
      <div class="flex flex-col gap-2">
        <RouterLink :to="{ name: 'document', params: { id: row.id } }" class="font-medium break-words">
          {{ row.title }}
        </RouterLink>
        <div class="flex flex-wrap items-center gap-2 text-[13px] text-muted-foreground">
          <Badge :variant="row.sharedWithCount ? 'default' : 'secondary'">
            {{ sharedText(row.sharedWithCount) }}
          </Badge>
          {{ formatEdited(row.updatedAt) }}
        </div>
        <div class="flex gap-2">
          <Button size="sm" variant="outline" @click="shareFor = row">
            Share
          </Button>
          <Button size="sm" variant="outline" @click="renameFor = row">
            Rename
          </Button>
        </div>
      </div>
    </template>

    <template #empty="{ filtered, search, clearFilters }">
      <EmptyState v-if="filtered" :title="`No document matches &quot;${search}&quot;`">
        <Button variant="outline" @click="clearFilters">
          Clear search
        </Button>
      </EmptyState>
      <EmptyState v-else title="No documents yet" description="Start with a blank page, or upload a .txt or .md file." />
    </template>
  </ListTable>

  <UploadDialog :open="uploadOpen" @uploaded="uploaded" @cancel="uploadOpen = false" />
  <RenameDialog :document="renameFor" @renamed="renamed" @cancel="renameFor = null" />
  <ShareDialog :document="shareFor" @changed="reload" @close="shareFor = null" />
</template>
