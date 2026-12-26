<script setup lang="ts">
import { LoaderCircle } from '@lucide/vue'
import { computed, reactive, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { ApiError } from '@/api/errors'
import AppAlert from '@/components/feedback/AppAlert.vue'
import FormField from '@/components/form/FormField.vue'
import PasswordInput from '@/components/form/PasswordInput.vue'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import AuthLayout from '@/layouts/AuthLayout.vue'
import { fieldErrors } from '@/lib/forms'
import { HOME_PATH, safeRedirect } from '@/router/guards'
import { useAuthStore } from '@/stores/auth'

const FIELDS = ['fullName', 'email', 'password'] as const
const MIN_PASSWORD_LENGTH = 8

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const form = reactive({ fullName: '', email: '', password: '' })
const submitting = ref(false)
const submitted = ref(false)
const refused = ref<Record<string, string>>({})
const serverError = ref<string | null>(null)

// A changed field drops the server's message about its old value.
for (const field of FIELDS) {
  watch(() => form[field], () => {
    refused.value = { ...refused.value, [field]: '' }
  })
}

const errors = computed(() => {
  const missing = {
    fullName: form.fullName.trim() ? '' : 'Enter your name.',
    email: form.email.trim() ? '' : 'Enter your email.',
    password: form.password.length >= MIN_PASSWORD_LENGTH ? '' : `Use at least ${MIN_PASSWORD_LENGTH} characters.`,
  }
  return Object.fromEntries(FIELDS.map(field => [field, refused.value[field] || (submitted.value ? missing[field] : '')])) as Record<typeof FIELDS[number], string>
})

async function createAccount() {
  submitted.value = true
  serverError.value = null
  refused.value = {}
  if (FIELDS.some(field => errors.value[field]))
    return

  submitting.value = true
  try {
    await auth.register(form.fullName, form.email, form.password)
    await router.replace(safeRedirect(route.query.redirect) ?? HOME_PATH)
  }
  catch (error) {
    refused.value = fieldErrors(error)
    if (!FIELDS.some(field => refused.value[field]))
      serverError.value = error instanceof ApiError ? error.message : 'Something went wrong. Please try again.'
  }
  finally {
    submitting.value = false
  }
}
</script>

<template>
  <AuthLayout>
    <Card as="section" aria-labelledby="register-title" class="w-full max-w-[420px]">
      <CardHeader class="gap-y-1 px-6 pt-6 pb-[18px]">
        <CardTitle id="register-title" as="h1" class="text-2xl tracking-[-0.015em]">
          Create your account
        </CardTitle>
        <CardDescription class="text-sm">
          You can start writing as soon as you sign up.
        </CardDescription>
      </CardHeader>

      <CardContent class="flex flex-col gap-[18px] px-6 py-[22px]">
        <AppAlert v-if="serverError" variant="danger" :title="serverError" />

        <form v-scroll-to-error class="flex flex-col gap-4" novalidate @submit.prevent="createAccount">
          <FormField id="full-name" v-slot="field" label="Full name" :error="errors.fullName">
            <Input v-model="form.fullName" v-bind="field" autocomplete="name" maxlength="100" class="h-11 text-base" />
          </FormField>

          <FormField id="email" v-slot="field" label="Email" :error="errors.email">
            <Input v-model="form.email" v-bind="field" type="email" autocomplete="username" placeholder="you@example.com" class="h-11 text-base" />
          </FormField>

          <FormField id="password" v-slot="field" label="Password" :error="errors.password" :hint="`At least ${MIN_PASSWORD_LENGTH} characters.`">
            <PasswordInput v-model="form.password" v-bind="field" autocomplete="new-password" class="h-11 text-base" />
          </FormField>

          <Button type="submit" size="lg" :disabled="submitting" data-test="create-account">
            <LoaderCircle v-if="submitting" class="animate-spin" aria-hidden="true" />
            {{ submitting ? 'Creating account…' : 'Create account' }}
          </Button>
        </form>
      </CardContent>

      <CardFooter class="px-6 py-3.5 text-[13px] text-muted-foreground">
        <span>Already have an account?
          <RouterLink :to="{ name: 'login', query: route.query }" class="font-medium text-foreground underline underline-offset-3">Sign in</RouterLink>
        </span>
      </CardFooter>
    </Card>
  </AuthLayout>
</template>
