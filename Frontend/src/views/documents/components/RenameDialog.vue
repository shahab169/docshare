<script setup lang="ts">
import type { DocumentDetails } from '@/services/documents'
import { LoaderCircle } from '@lucide/vue'
import { ref, watch } from 'vue'
import AppAlert from '@/components/feedback/AppAlert.vue'
import FormField from '@/components/form/FormField.vue'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { fieldErrors, pageError } from '@/lib/forms'
import { renameDocument } from '@/services/documents'

/** Renames a document from a list. Open while `document` is set. */
const props = defineProps<{ document: { id: string, title: string } | null }>()
const emit = defineEmits<{ renamed: [document: DocumentDetails], cancel: [] }>()

const title = ref('')
const titleError = ref('')
const error = ref<string | null>(null)
const saving = ref(false)

watch(() => props.document, (document) => {
  title.value = document?.title ?? ''
  titleError.value = ''
  error.value = null
}, { immediate: true })

async function rename() {
  titleError.value = title.value.trim() ? '' : 'Enter a title.'
  error.value = null
  if (!props.document || titleError.value)
    return
  saving.value = true
  try {
    emit('renamed', await renameDocument(props.document.id, title.value.trim()))
  }
  catch (failure) {
    titleError.value = fieldErrors(failure).title ?? ''
    error.value = pageError(failure, undefined, ['title'])
  }
  finally {
    saving.value = false
  }
}
</script>

<template>
  <Dialog :open="!!document" @update:open="value => !value && !saving && emit('cancel')">
    <DialogContent class="sm:max-w-[440px]" :show-close-button="false">
      <form v-scroll-to-error class="flex flex-col gap-4" novalidate @submit.prevent="rename">
        <DialogHeader>
          <DialogTitle class="text-lg">
            Rename document
          </DialogTitle>
          <DialogDescription>Everyone it is shared with sees the new name.</DialogDescription>
        </DialogHeader>

        <FormField id="document-title" v-slot="field" label="Title" :error="titleError">
          <Input v-model="title" v-bind="field" maxlength="200" autocomplete="off" />
        </FormField>
        <AppAlert v-if="error" variant="danger" :title="error" />

        <DialogFooter>
          <Button type="button" variant="outline" :disabled="saving" @click="emit('cancel')">
            Cancel
          </Button>
          <Button type="submit" :disabled="saving" data-test="rename">
            <LoaderCircle v-if="saving" class="animate-spin" aria-hidden="true" />
            Rename
          </Button>
        </DialogFooter>
      </form>
    </DialogContent>
  </Dialog>
</template>
