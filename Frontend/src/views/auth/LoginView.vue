<script setup lang="ts">
import { LoaderCircle } from '@lucide/vue'
import { computed, reactive, ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { ApiError } from '@/api/errors'
import UserIdentity from '@/components/display/UserIdentity.vue'
import AppAlert from '@/components/feedback/AppAlert.vue'
import FormField from '@/components/form/FormField.vue'
import PasswordInput from '@/components/form/PasswordInput.vue'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import AuthLayout from '@/layouts/AuthLayout.vue'
import { DEMO_PASSWORD, demoAccounts, showDemoAccounts } from '@/lib/demoAccounts'
import { HOME_PATH, safeRedirect } from '@/router/guards'
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const form = reactive({ email: '', password: '' })
const submitting = ref(false)
const submitted = ref(false)
const serverError = ref<string | null>(null)
const wrongPassword = ref(false)

const emailError = computed(() => submitted.value && !form.email.trim() ? 'Enter your email.' : '')
const passwordError = computed(() => submitted.value && !form.password ? 'Enter your password.' : '')
// A wrong password marks both fields: the server doesn't say which of the two was wrong.
const invalid = (fieldError: string) => (fieldError || wrongPassword.value ? 'true' as const : undefined)

async function signIn() {
  submitted.value = true
  serverError.value = null
  wrongPassword.value = false
  if (emailError.value || passwordError.value)
    return

  submitting.value = true
  try {
    await auth.login(form.email, form.password)
    await router.replace(safeRedirect(route.query.redirect) ?? HOME_PATH)
  }
  catch (error) {
    // The password is cleared after a refusal; that is not a missing field, so don't flag it as one.
    form.password = ''
    submitted.value = false
    serverError.value = error instanceof ApiError ? error.message : 'Something went wrong. Please try again.'
    wrongPassword.value = error instanceof ApiError && error.status === 401
  }
  finally {
    submitting.value = false
  }
}

function useDemoAccount(email: string) {
  form.email = email
  form.password = DEMO_PASSWORD
  return signIn()
}
</script>

<template>
  <AuthLayout>
    <Card as="section" aria-labelledby="sign-in-title" class="w-full max-w-[420px]">
      <CardHeader class="gap-y-1 px-6 pt-6 pb-[18px]">
        <CardTitle id="sign-in-title" as="h1" class="text-2xl tracking-[-0.015em]">
          Sign in
        </CardTitle>
        <CardDescription class="text-sm">
          Write documents and share them with your team.
        </CardDescription>
      </CardHeader>

      <CardContent class="flex flex-col gap-[18px] px-6 py-[22px]">
        <AppAlert v-if="serverError" variant="danger" :title="serverError" />

        <form v-scroll-to-error class="flex flex-col gap-4" novalidate @submit.prevent="signIn">
          <FormField id="email" v-slot="field" label="Email" :error="emailError">
            <Input
              v-model="form.email"
              v-bind="field"
              :aria-invalid="invalid(emailError)"
              type="email"
              autocomplete="username"
              placeholder="you@example.com"
              class="h-11 text-base"
            />
          </FormField>

          <FormField id="password" v-slot="field" label="Password" :error="passwordError">
            <PasswordInput
              v-model="form.password"
              v-bind="field"
              :aria-invalid="invalid(passwordError)"
              autocomplete="current-password"
              class="h-11 text-base"
            />
          </FormField>

          <Button type="submit" size="lg" :disabled="submitting" data-test="sign-in">
            <LoaderCircle v-if="submitting" class="animate-spin" aria-hidden="true" />
            {{ submitting ? 'Signing in…' : 'Sign in' }}
          </Button>
        </form>

        <section v-if="showDemoAccounts" aria-labelledby="demo-title" class="flex flex-col gap-3 border-t border-line-soft pt-[18px]">
          <h2 id="demo-title" class="text-[13px] text-muted-foreground">
            Or try a demo account
          </h2>
          <div v-for="account in demoAccounts" :key="account.email" class="flex items-center justify-between gap-3">
            <UserIdentity :name="account.fullName" :first-name="account.fullName" :email="account.email" class="text-sm" />
            <Button
              variant="outline"
              size="sm"
              :disabled="submitting"
              :aria-label="`Sign in as ${account.fullName}`"
              data-test="demo-account"
              @click="useDemoAccount(account.email)"
            >
              Use account
            </Button>
          </div>
        </section>
      </CardContent>

      <CardFooter class="px-6 py-3.5 text-[13px] text-muted-foreground">
        <span>New here?
          <RouterLink :to="{ name: 'register', query: route.query }" class="font-medium text-foreground underline underline-offset-3">Create an account</RouterLink>
        </span>
      </CardFooter>
    </Card>
  </AuthLayout>
</template>
