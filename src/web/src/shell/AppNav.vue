<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { useSessionStore } from '@/features/access/session-store'

const router = useRouter()
const session = useSessionStore()

/** Routes with a nav label that the user's roles allow. The API enforces the same rules; this hides what would fail. */
const items = computed(() =>
  router
    .getRoutes()
    .filter((r) => r.meta.nav !== undefined)
    .filter((r) => r.meta.roles === undefined || r.meta.roles.some((role) => session.hasRole(role)))
    .map((r) => ({ path: r.path, label: r.meta.nav! })),
)
</script>

<template>
  <nav aria-label="Main">
    <ul class="flex gap-4">
      <li v-for="item in items" :key="item.path">
        <RouterLink
          :to="item.path"
          class="text-sm font-medium text-slate-700 hover:text-slate-900"
          active-class="text-blue-800 underline"
        >
          {{ item.label }}
        </RouterLink>
      </li>
    </ul>
  </nav>
</template>
