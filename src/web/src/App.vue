<script setup lang="ts">
import { RouterView } from 'vue-router'
import { useSessionStore } from '@/features/access/session-store'
import AppNav from '@/shell/AppNav.vue'
import HealthStatus from '@/shell/HealthStatus.vue'
import SessionTimeout from '@/shell/SessionTimeout.vue'
import UserMenu from '@/shell/UserMenu.vue'
import AppLayout from '@/ui/AppLayout.vue'

const session = useSessionStore()
</script>

<template>
  <AppLayout app-name="CRM">
    <template v-if="session.status === 'signed-in'" #nav>
      <AppNav />
    </template>
    <template #status>
      <HealthStatus />
      <UserMenu v-if="session.status === 'signed-in'" />
    </template>
    <RouterView />
    <SessionTimeout v-if="session.status === 'signed-in'" />
  </AppLayout>
</template>
