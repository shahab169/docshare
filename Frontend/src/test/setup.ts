import { config, enableAutoUnmount } from '@vue/test-utils'
import { afterEach } from 'vitest'
import { vScrollToError } from '@/directives/scrollToError'

config.global.directives = { ...config.global.directives, 'scroll-to-error': vScrollToError }

// A dialog left open updates itself after the test file ends, when the browser is gone, and fails the whole run.
enableAutoUnmount(afterEach)
