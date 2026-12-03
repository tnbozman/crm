import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { apiFetch, apiSend, ApiError, type GetResponse, type PostResponse } from '@/api/client'

export type SessionUser = GetResponse<'/api/v1/access/me'>
type SignOutResponse = PostResponse<'/api/v1/access/sign-out'>
export type SessionStatus = 'unknown' | 'signed-in' | 'anonymous'

/** The CRM session as the SPA sees it: who is signed in and with which roles (from /api/v1/access/me). */
export const useSessionStore = defineStore('session', () => {
  const status = ref<SessionStatus>('unknown')
  const user = ref<SessionUser>()
  /** Set when the session ended because it was idle, for the sign-in page to say why. */
  const endedAfterIdleMinutes = ref<number>()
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
      endedAfterIdleMinutes.value = undefined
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

  /** The idle timeout passed: forget the user locally, then end the server session if it is still alive. */
  async function expire() {
    endedAfterIdleMinutes.value = Math.round(Number(user.value?.idleTimeoutSeconds ?? 0) / 60)
    becomeAnonymous()
    try {
      await apiSend('POST', '/api/v1/access/sign-out')
    } catch {
      // Usually 401: the server's idle timeout ended it first.
    }
  }

  /**
   * Ends the CRM session. Returns the URL that ends the identity provider's session too, when the user signed in
   * through one that supports RP-initiated logout; the caller navigates there.
   */
  async function signOut(): Promise<string | undefined> {
    const response = (await apiSend('POST', '/api/v1/access/sign-out')) as SignOutResponse
    becomeAnonymous()
    return response.identityProviderSignOutUrl ?? undefined
  }

  return {
    status,
    user,
    roles,
    endedAfterIdleMinutes,
    hasRole,
    load,
    ensureLoaded,
    signOut,
    expire,
    becomeAnonymous,
  }
})
