<script setup lang="ts">
import { ChevronsUpDown, LogOut } from '@lucide/vue'
import { useRouter } from 'vue-router'
import UserAvatar from '@/components/display/UserAvatar.vue'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { useAuthStore } from '@/stores/auth'

defineProps<{ collapsed?: boolean }>()

const auth = useAuthStore()
const router = useRouter()

function signOut() {
  auth.clear()
  return router.replace({ name: 'login' })
}
</script>

<template>
  <DropdownMenu v-if="auth.user">
    <DropdownMenuTrigger
      :aria-label="`Account menu for ${auth.user.fullName}`"
      :class="[
        'flex h-[52px] w-full items-center gap-2.5 rounded-lg px-2 text-left outline-none hover:bg-accent focus-visible:ring-3 focus-visible:ring-ring/30 aria-expanded:bg-accent',
        collapsed && 'justify-center px-0',
      ]"
      data-test="account-menu"
    >
      <UserAvatar :first-name="auth.user.fullName" :email="auth.user.email" strong />
      <template v-if="!collapsed">
        <span class="flex min-w-0 flex-1 flex-col">
          <span class="truncate text-sm font-medium">{{ auth.user.fullName }}</span>
          <span class="truncate text-xs text-muted-foreground">{{ auth.user.email }}</span>
        </span>
        <ChevronsUpDown class="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
      </template>
    </DropdownMenuTrigger>
    <DropdownMenuContent
      :side="collapsed ? 'right' : 'top'"
      :align="collapsed ? 'end' : 'start'"
      :side-offset="8"
      class="w-[224px] rounded-xl p-1.5 shadow-pop"
    >
      <DropdownMenuLabel class="flex flex-col px-2.5 py-2 font-normal">
        <span class="truncate text-sm font-semibold">{{ auth.user.fullName }}</span>
        <span class="truncate text-xs text-muted-foreground">{{ auth.user.email }}</span>
      </DropdownMenuLabel>
      <DropdownMenuSeparator />
      <DropdownMenuItem class="gap-2.5 rounded-lg px-2.5 py-2" data-test="sign-out" @select="signOut">
        <LogOut class="size-4" aria-hidden="true" />
        Sign out
      </DropdownMenuItem>
    </DropdownMenuContent>
  </DropdownMenu>
</template>
