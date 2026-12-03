<script setup lang="ts">
import { useRouter } from 'vue-router'
import { useSessionStore } from '@/features/access/session-store'
import AppButton from '@/ui/AppButton.vue'

const router = useRouter()
const session = useSessionStore()

async function signOut() {
  await session.signOut()
  await router.push({ name: 'sign-in' })
}
</script>

<template>
  <div class="flex items-center gap-3">
    <span class="text-sm">{{ session.user?.displayName }}</span>
    <AppButton label="Sign out" @click="signOut" />
  </div>
</template>
