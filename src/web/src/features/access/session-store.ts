import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { apiFetch, apiSend, ApiError, type GetResponse } from '@/api/client'

export type SessionUser = GetResponse<'/api/v1/access/me'>
export type SessionStatus = 'unknown' | 'signed-in' | 'anonymous'

/** The CRM session as the SPA sees it: who is signed in and with which roles (from /api/v1/access/me). */
export const useSessionStore = defineStore('session', () => {
  const status = ref<SessionStatus>('unknown')
  const user = ref<SessionUser>()
  let loading: Promise<void> | undefined

  const roles = computed(() => user.value?.roles ?? [])

  function hasRole(role: string) {
    return roles.value.includes(role)
  }

  function becomeAnonymous() {
    user.value = undefined
    status.value = 'anonymous'
  }

  async function load() {
    try {
      user.value = await apiFetch('/api/v1/access/me')
      status.value = 'signed-in'
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        becomeAnonymous()
        return
      }
      throw error
    }
  }

  /** Loads the session the first time it is needed; concurrent callers share one request. */
  function ensureLoaded(): Promise<void> {
    if (status.value !== 'unknown') {
      return Promise.resolve()
    }
    loading ??= load().finally(() => {
      loading = undefined
    })
    return loading
  }

  async function signOut() {
    await apiSend('POST', '/api/v1/access/sign-out')
    becomeAnonymous()
  }

  return { status, user, roles, hasRole, load, ensureLoaded, signOut, becomeAnonymous }
})
