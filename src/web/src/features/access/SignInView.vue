<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { apiFetch, devSignIn, type GetResponse } from '@/api/client'
import AppButton from '@/ui/AppButton.vue'
import { localReturnUrl } from './return-url'
import { useSessionStore } from './session-store'

type SignInOptions = GetResponse<'/api/v1/access/sign-in-options'>

const route = useRoute()
const router = useRouter()
const session = useSessionStore()
const options = ref<SignInOptions>()
const failed = ref(false)

const returnUrl = computed(() => localReturnUrl(route.query.returnUrl))

function signInHref(provider: string) {
  return `/api/v1/access/sign-in/${encodeURIComponent(provider)}?returnUrl=${encodeURIComponent(returnUrl.value)}`
}

async function signInAs(persona: string) {
  await devSignIn(persona)
  await session.load()
  await router.replace(returnUrl.value)
}

onMounted(async () => {
  try {
    options.value = await apiFetch('/api/v1/access/sign-in-options')
  } catch {
    failed.value = true
  }
})
</script>

<template>
  <section class="mx-auto max-w-md" aria-labelledby="sign-in-title">
    <h1 id="sign-in-title" class="text-xl font-semibold">Sign in</h1>
    <p v-if="session.endedAfterIdleMinutes !== undefined" role="status" class="mt-4">
      Your session ended after {{ session.endedAfterIdleMinutes }} minutes without activity.
    </p>
    <p v-if="failed" role="alert" class="mt-4">Sign-in is unavailable. Try again shortly.</p>
    <ul v-if="options" class="mt-4 flex flex-col gap-2">
      <li v-for="provider in options.providers" :key="provider.name">
        <a
          :href="signInHref(provider.name)"
          class="inline-flex rounded-md bg-blue-700 px-4 py-2 text-sm font-medium text-white hover:bg-blue-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
        >
          Sign in with {{ provider.displayName }}
        </a>
      </li>
    </ul>
    <section
      v-if="options && options.devPersonas.length > 0"
      class="mt-8"
      aria-labelledby="dev-title"
    >
      <h2 id="dev-title" class="text-lg font-semibold">Development personas</h2>
      <p class="mt-1 text-sm text-slate-700">
        Development only: sign in without the identity provider.
      </p>
      <ul class="mt-2 flex flex-col gap-2">
        <li v-for="persona in options.devPersonas" :key="persona.username">
          <AppButton
            :label="`${persona.displayName} (${persona.role})`"
            @click="signInAs(persona.username)"
          />
        </li>
      </ul>
    </section>
  </section>
</template>
