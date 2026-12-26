<script setup lang="ts">
import type { SharePermission } from '@/services/documents'
import { ChevronDown } from '@lucide/vue'
import { computed } from 'vue'
import { Button } from '@/components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'

/** What someone may do with a shared document. */
const props = defineProps<{ modelValue: SharePermission, label: string, disabled?: boolean }>()
const emit = defineEmits<{ 'update:modelValue': [role: SharePermission] }>()

const ROLES: Record<SharePermission, { name: string, can: string }> = {
  Edit: { name: 'Editor', can: 'Can read and change it' },
  View: { name: 'Viewer', can: 'Can only read it' },
}

const chosen = computed({
  get: () => props.modelValue,
  set: (role) => {
    if (role !== props.modelValue)
      emit('update:modelValue', role)
  },
})
</script>

<template>
  <DropdownMenu>
    <DropdownMenuTrigger as-child>
      <Button variant="outline" size="sm" :disabled="disabled" :aria-label="`${label}: ${ROLES[modelValue].name}`" data-test="role">
        {{ ROLES[modelValue].name }}
        <ChevronDown class="size-3" aria-hidden="true" />
      </Button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="end" class="min-w-[200px]">
      <DropdownMenuRadioGroup v-model="chosen">
        <DropdownMenuRadioItem v-for="(role, key) in ROLES" :key="key" :value="key" :data-test="`role-${key}`">
          <span class="flex flex-col">
            {{ role.name }}
            <span class="text-xs text-muted-foreground">{{ role.can }}</span>
          </span>
        </DropdownMenuRadioItem>
      </DropdownMenuRadioGroup>
    </DropdownMenuContent>
  </DropdownMenu>
</template>
