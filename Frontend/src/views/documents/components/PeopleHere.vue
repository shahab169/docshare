<script setup lang="ts">
import type { LiveViewer } from '@/services/liveDocument'
import { computed } from 'vue'
import IconTooltip from '@/components/display/IconTooltip.vue'
import UserAvatar from '@/components/display/UserAvatar.vue'

/** The other people who have the document open, as overlapping avatars. A green dot marks who is editing. */
const props = defineProps<{ people: LiveViewer[], editorId?: string, ownerId?: string }>()

const MAX_SHOWN = 3
/** Dark enough for white initials. */
const COLORS = ['#2563eb', '#b45309', '#7c3aed', '#0f766e', '#be185d', '#4d7c0f']

/** Picked by the person's id, so it rarely changes; two people only share a colour when all are taken. */
const colors = computed(() => {
  const chosen = new Map<string, string>()
  for (const { userId } of [...props.people].sort((a, b) => a.userId.localeCompare(b.userId))) {
    const start = [...userId].reduce((sum, letter) => sum + letter.charCodeAt(0), 0)
    const options = COLORS.map((_, index) => COLORS[(start + index) % COLORS.length]!)
    const taken = [...chosen.values()]
    chosen.set(userId, options.find(color => !taken.includes(color)) ?? options[0]!)
  }
  return chosen
})

// Whoever is editing always comes first, so they are never hidden behind the "+2".
const ordered = computed(() => [...props.people].sort((a, b) => Number(b.userId === props.editorId) - Number(a.userId === props.editorId)))
const shown = computed(() => ordered.value.slice(0, MAX_SHOWN))
const more = computed(() => ordered.value.slice(MAX_SHOWN))

function describe(person: LiveViewer) {
  const notes = [person.userId === props.ownerId && 'Owner', person.userId === props.editorId ? 'Editing now' : 'Here now']
  return `${person.fullName} · ${notes.filter(Boolean).join(' · ')}`
}
</script>

<template>
  <ul class="isolate flex items-center -space-x-1" aria-label="Also here" data-test="others">
    <li v-for="(person, index) in shown" :key="person.userId" :class="['relative', index > 0 && 'hidden sm:block']" :style="{ zIndex: MAX_SHOWN - index }">
      <IconTooltip :label="describe(person)" wrap>
        <span class="relative block rounded-full ring-2 ring-card">
          <UserAvatar :first-name="person.fullName" :color="colors.get(person.userId)" />
          <span
            v-if="person.userId === editorId"
            class="absolute right-0 bottom-0 size-2.5 rounded-full bg-emerald-500 ring-2 ring-card"
            data-test="editing-dot"
          />
        </span>
      </IconTooltip>
      <span class="sr-only">{{ describe(person) }}</span>
    </li>
    <li v-if="more.length" class="hidden sm:block">
      <IconTooltip :label="more.map(person => person.fullName).join(', ')" wrap>
        <span class="flex size-[34px] items-center justify-center rounded-full bg-muted text-xs font-semibold text-muted-foreground ring-2 ring-card">
          +{{ more.length }}
        </span>
      </IconTooltip>
    </li>
  </ul>
</template>
