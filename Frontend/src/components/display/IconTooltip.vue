<script setup lang="ts">
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'

/**
 * Names an icon button when it is pointed at or focused. The button keeps its own `aria-label`.
 * Use `wrap` around a button that can be disabled or that opens a menu: the hint then hangs on a span around it.
 */
defineProps<{ label: string, side?: 'top' | 'right' | 'bottom' | 'left', wrap?: boolean }>()
</script>

<template>
  <TooltipProvider :delay-duration="300">
    <Tooltip>
      <TooltipTrigger as-child>
        <span v-if="wrap" class="inline-flex"><slot /></span>
        <slot v-else />
      </TooltipTrigger>
      <TooltipContent :side="side ?? 'bottom'" :side-offset="6">
        {{ label }}
      </TooltipContent>
    </Tooltip>
  </TooltipProvider>
</template>
