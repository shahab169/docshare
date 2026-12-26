<script setup lang="ts">
import type { User } from '@/services/auth'
import type { DocumentShare, SharePermission } from '@/services/documents'
import { LoaderCircle } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import UserIdentity from '@/components/display/UserIdentity.vue'
import AppAlert from '@/components/feedback/AppAlert.vue'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { fieldErrors, pageError } from '@/lib/forms'
import { changeShare, listShares, shareDocument, unshareDocument } from '@/services/documents'
import { useAuthStore } from '@/stores/auth'
import PersonLookup from './PersonLookup.vue'
import RoleSelect from './RoleSelect.vue'

/** Who can open a document, for its owner: find people and share it with them, or remove one. Open while `document` is set. */
const props = defineProps<{ document: { id: string, title: string } | null }>()
const emit = defineEmits<{ changed: [], close: [] }>()

const auth = useAuthStore()
const shares = ref<DocumentShare[] | null>(null)
const error = ref<string | null>(null)
const sharing = ref<string | null>(null)
/** Whose access is being changed or removed right now. */
const changing = ref<string | null>(null)
const withAccess = computed(() => shares.value && new Set(shares.value.map(item => item.user.id)))

async function load(id: string) {
  try {
    const found = await listShares(id)
    if (props.document?.id === id)
      shares.value = found
  }
  catch (failure) {
    error.value = pageError(failure) ?? 'Couldn\'t load who has access. Close this window and try again.'
  }
}

watch(() => props.document?.id, (id) => {
  shares.value = null
  error.value = null
  if (id)
    void load(id)
}, { immediate: true })

async function share(user: User, permission: SharePermission) {
  if (!props.document)
    return
  error.value = null
  sharing.value = user.id
  try {
    shares.value = await shareDocument(props.document.id, user.email, permission)
    emit('changed')
  }
  catch (failure) {
    error.value = fieldErrors(failure).email ?? pageError(failure)
  }
  finally {
    sharing.value = null
  }
}

function remove(userId: string) {
  return change(userId, id => unshareDocument(id, userId))
}
function setRole(userId: string, permission: SharePermission) {
  return change(userId, id => changeShare(id, userId, permission))
}

async function change(userId: string, call: (documentId: string) => Promise<DocumentShare[]>) {
  if (!props.document)
    return
  error.value = null
  changing.value = userId
  try {
    shares.value = await call(props.document.id)
    emit('changed')
  }
  catch (failure) {
    error.value = pageError(failure)
  }
  finally {
    changing.value = null
  }
}
</script>

<template>
  <Dialog :open="!!document" @update:open="value => !value && emit('close')">
    <DialogContent class="sm:max-w-[500px]">
      <DialogHeader class="min-w-0 pr-8">
        <DialogTitle class="text-lg break-words">
          Share “{{ document?.title }}”
        </DialogTitle>
        <DialogDescription>Editors can change this document, viewers can only read it. You stay the owner.</DialogDescription>
      </DialogHeader>

      <PersonLookup v-if="document" :key="document.id" :document-id="document.id" :with-access="withAccess" :sharing="sharing" @share="share" />
      <AppAlert v-if="error" variant="danger" :title="error" />

      <section aria-labelledby="people-title" class="flex min-w-0 flex-col gap-3">
        <h3 id="people-title" class="text-sm font-medium">
          People with access
        </h3>
        <div class="flex max-h-[24vh] flex-col gap-3 overflow-y-auto">
          <div v-if="auth.user" class="flex items-center justify-between gap-3">
            <UserIdentity :name="auth.user.fullName" :first-name="auth.user.fullName" :email="auth.user.email" you />
            <Badge variant="secondary">
              Owner
            </Badge>
          </div>
          <LoaderCircle v-if="!shares && !error" class="size-5 animate-spin self-center text-muted-foreground" aria-label="Loading" />
          <div v-for="item in shares ?? []" :key="item.user.id" class="flex items-center justify-between gap-3" data-test="share-row">
            <UserIdentity :name="item.user.fullName" :first-name="item.user.fullName" :email="item.user.email" />
            <div class="flex shrink-0 items-center gap-2">
              <RoleSelect
                :model-value="item.permission"
                :label="`Role of ${item.user.fullName}`"
                :disabled="changing !== null"
                @update:model-value="role => setRole(item.user.id, role)"
              />
              <Button
                variant="outline"
                size="sm"
                :disabled="changing !== null"
                :aria-label="`Remove ${item.user.fullName}`"
                data-test="unshare"
                @click="remove(item.user.id)"
              >
                Remove
              </Button>
            </div>
          </div>
        </div>
      </section>

      <DialogFooter>
        <Button data-test="done" @click="emit('close')">
          Done
        </Button>
      </DialogFooter>
    </DialogContent>
  </Dialog>
</template>
