<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { onUnauthorized } from '@/api/client'
import { useSessionStore } from '@/features/access/session-store'
import AppButton from '@/ui/AppButton.vue'
import AppDialog from '@/ui/AppDialog.vue'

/** How long before the idle timeout the warning appears. */
const warningMs = 2 * 60_000
/** Activity renews the server session at most this often. */
const renewEveryMs = 60_000

const router = useRouter()
const session = useSessionStore()
const warning = ref(false)
// The OpenAPI type is number | string (ASP.NET Core accepts numbers as strings on input); the API writes a number.
const timeoutMs = computed(() => Number(session.user?.idleTimeoutSeconds ?? 900) * 1000)

let lastRenewal = Date.now()
let warningTimer: ReturnType<typeof setTimeout> | undefined
let expiryTimer: ReturnType<typeof setTimeout> | undefined

function schedule() {
  clearTimeout(warningTimer)
  clearTimeout(expiryTimer)
  warningTimer = setTimeout(() => (warning.value = true), timeoutMs.value - warningMs)
  expiryTimer = setTimeout(expire, timeoutMs.value)
}

async function renew() {
  lastRenewal = Date.now()
  try {
    await session.load()
  } catch {
    // A network failure leaves the timers as they are; a 401 is handled by toSignIn.
  }
}

function onActivity() {
  if (warning.value) {
    return // the warning needs an explicit answer, so a stray key press does not hide it
  }
  schedule()
  if (Date.now() - lastRenewal >= renewEveryMs) {
    void renew()
  }
}

async function staySignedIn() {
  warning.value = false
  schedule()
  await renew()
}

function signInPage() {
  return { name: 'sign-in', query: { returnUrl: router.currentRoute.value.fullPath } }
}

async function expire() {
  warning.value = false
  const returnTo = signInPage()
  await session.expire()
  await router.push(returnTo)
}

async function toSignIn() {
  if (session.status !== 'signed-in') {
    return
  }
  const returnTo = signInPage()
  session.becomeAnonymous()
  await router.push(returnTo)
}

let stopListening: (() => void) | undefined

onMounted(() => {
  stopListening = onUnauthorized(() => void toSignIn())
  document.addEventListener('keydown', onActivity)
  document.addEventListener('pointerdown', onActivity)
  schedule()
})

onUnmounted(() => {
  stopListening?.()
  document.removeEventListener('keydown', onActivity)
  document.removeEventListener('pointerdown', onActivity)
  clearTimeout(warningTimer)
  clearTimeout(expiryTimer)
})
</script>

<template>
  <AppDialog
    :visible="warning"
    header="Session ending soon"
    role="alertdialog"
    @update:visible="(open) => !open && staySignedIn()"
  >
    <p>You will be signed out in two minutes because the CRM has not been used.</p>
    <template #footer>
      <AppButton label="Stay signed in" @click="staySignedIn" />
    </template>
  </AppDialog>
</template>
