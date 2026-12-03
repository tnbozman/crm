<script setup lang="ts">
import { useRouter } from 'vue-router'
import { useSessionStore } from '@/features/access/session-store'
import AppButton from '@/ui/AppButton.vue'
import { leaveApp } from './leave-app'

const router = useRouter()
const session = useSessionStore()

async function signOut() {
  const identityProviderSignOutUrl = await session.signOut()
  if (identityProviderSignOutUrl !== undefined) {
    leaveApp(identityProviderSignOutUrl) // the provider returns the browser to the sign-in page
    return
  }
  await router.push({ name: 'sign-in' })
}
</script>

<template>
  <div class="flex items-center gap-3">
    <span class="text-sm">{{ session.user?.displayName }}</span>
    <AppButton label="Sign out" @click="signOut" />
  </div>
</template>
