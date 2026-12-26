<script setup lang="ts">
import type { DocumentListItem } from '@/services/documents'
import { FileText } from '@lucide/vue'
import { RouterLink } from 'vue-router'
import { tableColumns } from '@/components/data/columns'
import ListTable from '@/components/data/ListTable.vue'
import UserIdentity from '@/components/display/UserIdentity.vue'
import EmptyState from '@/components/feedback/EmptyState.vue'
import PageHeader from '@/components/page/PageHeader.vue'
import { Button } from '@/components/ui/button'
import { formatEdited } from '@/lib/date'
import { listSharedDocuments } from '@/services/documents'

const { TableColumn } = tableColumns<DocumentListItem>()
</script>

<template>
  <PageHeader title="Shared with me" description="Other people own these documents and gave you access." />

  <ListTable
    label="Shared with me"
    :noun="['document', 'documents']"
    :fetch="listSharedDocuments"
    default-sort="updated"
    default-dir="desc"
    storage-key="shared-documents"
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
    <TableColumn field="owner" label="Owner">
      <template #default="{ row }">
        <UserIdentity :name="row.owner.fullName" :first-name="row.owner.fullName" :email="row.owner.email" data-test="owner" />
      </template>
    </TableColumn>
    <TableColumn field="updatedAt" label="Last edited" sortable="updated" first-dir="desc" class="whitespace-nowrap text-muted-foreground">
      <template #default="{ row }">
        {{ formatEdited(row.updatedAt) }}
      </template>
    </TableColumn>

    <template #mobile="{ row }">
      <div class="flex flex-col gap-1">
        <RouterLink :to="{ name: 'document', params: { id: row.id } }" class="font-medium break-words">
          {{ row.title }}
        </RouterLink>
        <span class="text-[13px] text-muted-foreground">{{ row.owner.fullName }} · {{ formatEdited(row.updatedAt) }}</span>
      </div>
    </template>

    <template #empty="{ filtered, search, clearFilters }">
      <EmptyState v-if="filtered" :title="`No document matches &quot;${search}&quot;`">
        <Button variant="outline" @click="clearFilters">
          Clear search
        </Button>
      </EmptyState>
      <EmptyState v-else title="Nothing shared with you yet" description="When someone shares a document with your email, it shows up here." />
    </template>
  </ListTable>
</template>
