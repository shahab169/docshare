<script setup lang="ts">
import { RouterLink } from 'vue-router'
import { Button } from '@/components/ui/button'
import { HOME_PATH } from '@/router/guards'
</script>

<template>
  <main class="flex min-h-svh flex-col items-center justify-center gap-4 bg-background p-6 text-center">
    <h1 class="text-2xl font-semibold">
      Page not found
    </h1>
    <p class="text-sm text-muted-foreground">
      The page you opened does not exist.
    </p>
    <Button as-child>
      <RouterLink :to="HOME_PATH">
        Go to My documents
      </RouterLink>
    </Button>
  </main>
</template>
