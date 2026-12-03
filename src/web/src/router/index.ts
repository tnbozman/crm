import { createRouter, createWebHistory, type RouteRecordRaw, type RouterHistory } from 'vue-router'
import HomeView from '@/views/HomeView.vue'
import { Roles } from '@/features/access/roles'
import { installSessionGuard } from './guard'

declare module 'vue-router' {
  interface RouteMeta {
    /** Open to anonymous visitors. Every other route needs a signed-in user (as the API's fallback policy). */
    public?: boolean
    /** The user needs one of these roles. The API enforces the same rule; this only keeps the UI honest. */
    roles?: readonly string[]
    /** The navigation label, for routes that appear in the shell's menu. */
    nav?: string
  }
}

const developmentRoutes: RouteRecordRaw[] = import.meta.env.DEV
  ? [{ path: '/ui-sample', name: 'ui-sample', component: () => import('@/views/UiSampleView.vue') }]
  : []

export const routes: RouteRecordRaw[] = [
  { path: '/', name: 'home', component: HomeView, meta: { nav: 'Home' } },
  {
    path: '/sign-in',
    name: 'sign-in',
    component: () => import('@/features/access/SignInView.vue'),
    meta: { public: true },
  },
  {
    path: '/admin/users',
    name: 'admin-users',
    component: () => import('@/features/access/AdminUsersView.vue'),
    meta: { roles: [Roles.Admin], nav: 'Users' },
  },
  {
    path: '/not-authorised',
    name: 'not-authorised',
    component: () => import('@/views/NotAuthorisedView.vue'),
  },
  ...developmentRoutes,
]

export function createAppRouter(history: RouterHistory = createWebHistory()) {
  const router = createRouter({ history, routes })
  installSessionGuard(router)
  return router
}
