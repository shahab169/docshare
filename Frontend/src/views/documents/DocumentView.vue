<script setup lang="ts">
import { ArrowLeft, Check, CircleAlert, Eye, LoaderCircle, Save, UserPlus } from '@lucide/vue'
import { useEventListener } from '@vueuse/core'
import { computed, ref, watch } from 'vue'
import { onBeforeRouteLeave, onBeforeRouteUpdate, RouterLink, useRoute, useRouter } from 'vue-router'
import IconTooltip from '@/components/display/IconTooltip.vue'
import AppAlert from '@/components/feedback/AppAlert.vue'
import ConfirmDialog from '@/components/feedback/ConfirmDialog.vue'
import EmptyState from '@/components/feedback/EmptyState.vue'
import ServerErrorState from '@/components/feedback/ServerErrorState.vue'
import { Badge } from '@/components/ui/badge'
import Skeleton from '@/components/feedback/Skeleton.vue'
import { Button } from '@/components/ui/button'
import { useAuthStore } from '@/stores/auth'
import DocumentEditor from './components/DocumentEditor.vue'
import PeopleHere from './components/PeopleHere.vue'
import ShareDialog from './components/ShareDialog.vue'
import { useDocumentSession } from './useDocumentSession'

const UNTITLED = 'Untitled document'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const session = useDocumentSession()
const { stored, title, content, state, saving, saveError, conflict, unsaved, lockedBy, others, canEdit, editable } = session

const shareOpen = ref(false)
/** Remounts the editor when another document opens, but not when a new one gets its id. */
const editorKey = ref(0)
/** The first save changes the address, which isn't leaving the document. */
let movingToOwnAddress = false
let leaving = false

const isOwner = computed(() => !stored.value || stored.value.access === 'Owner')
const backTo = computed(() => ({ name: isOwner.value ? 'my-documents' : 'shared-documents' }))
const pageTitle = computed(() => title.value.trim() || UNTITLED)
const notice = computed(() => {
  if (!canEdit.value) {
    return lockedBy.value
      ? `${lockedBy.value.fullName} is editing. You see the changes live.`
      : 'You can view this document. Changes show up live.'
  }
  return lockedBy.value && !conflict.value
    ? `${lockedBy.value.fullName} is editing. You see the changes live, and can edit when they stop.`
    : undefined
})
const conflictTitle = computed(() => {
  if (conflict.value?.viewOnly)
    return 'You can now only view this document'
  return conflict.value?.by ? `${conflict.value.by} is editing this document` : 'This document was changed somewhere else'
})

watch(() => route.params.id, (id) => {
  // The first save of a new document only moves it to its own address.
  if (typeof id === 'string' && id === stored.value?.id)
    return
  editorKey.value++
  if (typeof id === 'string')
    void session.open(id)
  else
    session.openNew()
}, { immediate: true })

async function moveToOwnAddress() {
  if (!stored.value || route.name !== 'new-document')
    return
  movingToOwnAddress = true
  await router.replace({ name: 'document', params: { id: stored.value.id } })
  movingToOwnAddress = false
}
// Not while leaving: that would replace the page the user is going to.
watch(() => stored.value?.id, () => {
  if (!leaving)
    void moveToOwnAddress()
})

// The router sets a general title on every move, so this follows the address too.
watch([pageTitle, state, () => route.fullPath], () => {
  if (state.value === 'ready')
    document.title = `${pageTitle.value} · Team Docs`
}, { immediate: true, flush: 'post' })

async function share() {
  if (await session.saveQuietly())
    shareOpen.value = true
}

async function keepAsCopy() {
  const copy = await session.keepAsCopy()
  if (copy)
    await router.push({ name: 'document', params: { id: copy.id } })
}

useEventListener(window, 'keydown', (event) => {
  if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 's') {
    event.preventDefault()
    void session.save()
  }
})

// ── Leaving with unsaved changes ──
useEventListener(window, 'beforeunload', (event) => {
  if (unsaved.value)
    event.preventDefault()
})

const leave = ref<((go: boolean) => void) | null>(null)
async function saveOrConfirm() {
  // Nothing can be saved once the session ended, so don't hold the way to the sign-in page.
  if (movingToOwnAddress || !unsaved.value || !auth.isAuthenticated)
    return true
  leaving = true
  const go = await session.saveQuietly() || !auth.isAuthenticated || await new Promise<boolean>((resolve) => {
    leave.value = (answer) => {
      leave.value = null
      resolve(answer)
    }
  })
  leaving = false
  // A new document may have been stored just now.
  if (!go)
    setTimeout(moveToOwnAddress)
  return go
}
onBeforeRouteLeave(saveOrConfirm)
onBeforeRouteUpdate(saveOrConfirm)
</script>

<template>
  <div class="flex min-h-svh flex-col bg-background">
    <header class="sticky top-0 z-20 flex h-16 items-center gap-2 border-b bg-card px-3 md:gap-3 md:px-5">
      <IconTooltip label="Back to documents" wrap>
        <Button as-child variant="ghost" size="icon">
          <RouterLink :to="backTo" aria-label="Back to documents" data-test="back">
            <ArrowLeft />
          </RouterLink>
        </Button>
      </IconTooltip>

      <template v-if="state === 'ready'">
        <div class="flex min-w-0 flex-1 flex-col">
          <input
            v-if="isOwner"
            :value="title"
            aria-label="Document title"
            :placeholder="UNTITLED"
            maxlength="200"
            autocomplete="off"
            class="h-7 w-full min-w-0 rounded-md border border-transparent bg-transparent px-1.5 text-base font-semibold text-ellipsis outline-none placeholder:text-muted-foreground hover:border-border focus:border-ring md:max-w-[480px]"
            data-test="title"
            :disabled="!editable"
            @input="session.setTitle(($event.target as HTMLInputElement).value)"
          >
          <h1 v-else class="truncate px-1.5 text-base leading-7 font-semibold" data-test="title">
            {{ title }}
          </h1>
          <!-- Always one line high, so nothing moves when the text changes. -->
          <div class="flex h-[18px] min-w-0 items-center gap-1.5 px-[7px] text-xs text-muted-foreground">
            <span
              v-if="canEdit"
              role="status"
              :class="['flex shrink-0 items-center gap-1', (saveError || conflict) && 'font-medium text-danger']"
              data-test="save-status"
            >
              <template v-if="saveError || conflict"><CircleAlert class="size-3.5" aria-hidden="true" />Changes not saved</template>
              <template v-else-if="unsaved">Saving…</template>
              <template v-else-if="stored"><Check class="size-3.5 text-emerald-600 dark:text-emerald-400" aria-hidden="true" />Saved</template>
              <template v-else>Not saved yet</template>
            </span>
            <template v-if="!isOwner">
              <span v-if="canEdit" aria-hidden="true">·</span>
              <span class="truncate" data-test="shared-by">Shared by {{ stored?.owner.fullName }}</span>
            </template>
          </div>
        </div>

        <div class="flex shrink-0 items-center gap-2 md:gap-3">
          <template v-if="others.length">
            <PeopleHere :people="others" :editor-id="lockedBy?.userId" :owner-id="stored?.owner.id" />
            <span class="hidden h-6 border-l sm:block" aria-hidden="true" />
          </template>
          <Button v-if="canEdit" variant="outline" class="h-9" :disabled="saving || !!conflict || !!lockedBy" data-test="save" @click="session.save">
            <LoaderCircle v-if="saving" class="animate-spin" aria-hidden="true" />
            <Save v-else aria-hidden="true" />
            <span class="sr-only sm:not-sr-only">Save now</span>
          </Button>
          <Badge v-else variant="secondary" class="h-7 gap-1.5 px-2.5" data-test="view-only">
            <Eye aria-hidden="true" />
            View only
          </Badge>
          <Button v-if="isOwner" class="h-9" data-test="open-share" @click="share">
            <UserPlus aria-hidden="true" />
            <span class="sr-only sm:not-sr-only">Share</span>
          </Button>
        </div>
      </template>
    </header>

    <main class="flex flex-1 flex-col">
      <template v-if="state === 'ready'">
        <div v-if="conflict" class="mx-auto w-full max-w-[840px] px-3 pt-4" data-test="conflict">
          <AppAlert variant="danger" :title="conflictTitle">
            Your latest changes aren't saved. Keep them as a new document of your own, or drop them and see the current text.
            <span v-if="saveError" class="block text-danger">{{ saveError }}</span>
            <span class="mt-2 flex flex-wrap gap-2">
              <Button variant="outline" size="sm" :disabled="saving" data-test="keep-copy" @click="keepAsCopy">
                Keep mine as a copy
              </Button>
              <Button variant="outline" size="sm" :disabled="saving" data-test="show-latest" @click="session.showLatest">
                Drop mine and show current
              </Button>
            </span>
          </AppAlert>
        </div>
        <div v-else-if="saveError" class="mx-auto w-full max-w-[840px] px-3 pt-4">
          <AppAlert variant="danger" title="We couldn't save your changes">
            {{ saveError }} Keep this page open so you don't lose them.
            <template #action>
              <Button variant="outline" size="sm" :disabled="saving" data-test="retry-save" @click="session.save">
                Try again
              </Button>
            </template>
          </AppAlert>
        </div>
        <DocumentEditor :key="editorKey" :content="content" :editable="editable" :toolbar="canEdit" :notice="notice" :dimmed="!!conflict" @change="session.setContent" />
      </template>

      <!-- The page as it will look, so opening a document doesn't flash. -->
      <div v-else-if="state === 'loading'" role="status" aria-label="Loading document">
        <div class="min-h-[45px] border-b bg-card" />
        <div class="px-3 py-6 md:px-6 md:py-8">
          <div class="mx-auto flex min-h-[70vh] w-full max-w-[816px] flex-col gap-4 rounded-xl border bg-card px-5 py-8 md:px-16 md:py-14">
            <Skeleton v-for="width in ['w-2/5', 'w-full', 'w-11/12', 'w-3/5']" :key="width" :class="['h-4', width]" />
          </div>
        </div>
      </div>

      <div v-else-if="state === 'denied'" class="flex flex-1 items-center justify-center" data-test="denied">
        <EmptyState
          title="You don't have access to this document"
          :description="`It doesn't exist, or it isn't shared with ${auth.user?.email}. Ask the owner to share it with that email.`"
        >
          <Button as-child variant="outline">
            <RouterLink :to="{ name: 'my-documents' }">
              Go to My documents
            </RouterLink>
          </Button>
        </EmptyState>
      </div>

      <ServerErrorState v-else title="Couldn't load this document." @retry="session.open(String(route.params.id))" />
    </main>

    <ShareDialog :document="shareOpen ? stored : null" @close="shareOpen = false" />
    <ConfirmDialog
      :open="!!leave"
      title="Leave without saving?"
      description="Your latest changes to this document will be lost."
      confirm-text="Leave"
      cancel-text="Keep editing"
      danger
      @confirm="leave?.(true)"
      @cancel="leave?.(false)"
    />
  </div>
</template>
