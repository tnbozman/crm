import type { Router } from 'vue-router'
import { useSessionStore } from '@/features/access/session-store'

/**
 * Sends anonymous visitors to sign-in (remembering where they were going) and users without a route's role to the
 * not-authorised page. The API enforces the same rules; the guard only stops the UI offering what would be refused.
 */
export function installSessionGuard(router: Router) {
  router.beforeEach(async (to) => {
    const session = useSessionStore()
    await session.ensureLoaded()

    if (to.meta.public) {
      return to.name === 'sign-in' && session.status === 'signed-in' ? { name: 'home' } : true
    }
    if (session.status !== 'signed-in') {
      return { name: 'sign-in', query: { returnUrl: to.fullPath } }
    }
    const roles = to.meta.roles
    if (roles !== undefined && !roles.some((role) => session.hasRole(role))) {
      return { name: 'not-authorised' }
    }
    return true
  })
}
