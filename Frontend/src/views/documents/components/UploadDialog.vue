<script setup lang="ts">
import type { DocumentDetails } from '@/services/documents'
import { LoaderCircle } from '@lucide/vue'
import { ref, watch } from 'vue'
import AppAlert from '@/components/feedback/AppAlert.vue'
import FileField from '@/components/form/FileField.vue'
import FormField from '@/components/form/FormField.vue'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { ACCEPTED_FILES, fileProblem } from '@/lib/documentFile'
import { fieldErrors, pageError } from '@/lib/forms'
import { uploadDocument } from '@/services/documents'

/** Turns a text file into a new document. */
const props = defineProps<{ open: boolean }>()
const emit = defineEmits<{ uploaded: [document: DocumentDetails], cancel: [] }>()

const file = ref<File | null>(null)
const fileError = ref('')
const error = ref<string | null>(null)
const uploading = ref(false)

watch(() => props.open, () => {
  file.value = null
  fileError.value = ''
  error.value = null
})
watch(file, (chosen) => {
  error.value = null
  fileError.value = chosen ? fileProblem(chosen) ?? '' : ''
})

async function upload() {
  fileError.value = fileProblem(file.value) ?? ''
  error.value = null
  if (!file.value || fileError.value)
    return
  uploading.value = true
  try {
    emit('uploaded', await uploadDocument(file.value))
  }
  catch (failure) {
    fileError.value = fieldErrors(failure).file ?? ''
    error.value = pageError(failure, undefined, ['file'])
  }
  finally {
    uploading.value = false
  }
}
</script>

<template>
  <Dialog :open="open" @update:open="value => !value && !uploading && emit('cancel')">
    <DialogContent class="sm:max-w-[480px]" :show-close-button="false">
      <form v-scroll-to-error class="flex min-w-0 flex-col gap-4" novalidate @submit.prevent="upload">
        <DialogHeader>
          <DialogTitle class="text-lg">
            Upload a file
          </DialogTitle>
          <DialogDescription>Your file becomes a new document that you can edit. The file itself isn't kept.</DialogDescription>
        </DialogHeader>

        <FormField id="upload-file" v-slot="field" label="File" :error="fileError">
          <FileField v-model="file" v-bind="field" :accept="ACCEPTED_FILES" hint=".txt or .md, up to 1 MB" />
        </FormField>
        <AppAlert v-if="error" variant="danger" :title="error" />

        <DialogFooter>
          <Button type="button" variant="outline" :disabled="uploading" @click="emit('cancel')">
            Cancel
          </Button>
          <Button type="submit" :disabled="uploading" data-test="upload">
            <LoaderCircle v-if="uploading" class="animate-spin" aria-hidden="true" />
            Create document
          </Button>
        </DialogFooter>
      </form>
    </DialogContent>
  </Dialog>
</template>
