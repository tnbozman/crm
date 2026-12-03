import { render } from '@testing-library/vue'
import { http, HttpResponse } from 'msw'
import OpenVue from 'openvue/config'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory } from 'vue-router'
import App from '@/App.vue'
import { createAppRouter } from '@/router'
import { openVueOptions } from '@/ui/openvue'
import { server } from './server'

export type TestUser = { displayName: string; roles: string[] }

/** A signed-in Sales user, the default for app tests that are not about the session. */
export const salesUser: TestUser = { displayName: 'Sam Sales', roles: ['Sales'] }

/** Answers /api/v1/access/me as the given user, or 401 when there is none. */
export function useSession(user: TestUser | null) {
  server.use(
    http.get('/api/v1/access/me', () =>
      user === null
        ? new HttpResponse(null, { status: 401 })
        : HttpResponse.json({ id: '1', email: null, idleTimeoutSeconds: 900, ...user }),
    ),
  )
}

/** Renders the whole app shell at the given route with a fresh router and store, signed in as `user` (null: anonymous). */
export async function renderApp(route = '/', user: TestUser | null = salesUser) {
  useSession(user)
  const pinia = createPinia()
  setActivePinia(pinia)
  const router = createAppRouter(createMemoryHistory())
  await router.push(route)
  await router.isReady()
  const result = render(App, { global: { plugins: [router, pinia, [OpenVue, openVueOptions]] } })
  return { ...result, router }
}
