import { http, HttpResponse } from 'msw'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it } from 'vitest'
import { createMemoryHistory } from 'vue-router'
import { server } from '@/test/server'
import { createAppRouter } from '.'

function signedInAs(...roles: string[]) {
  server.use(
    http.get('/api/v1/access/me', () =>
      HttpResponse.json({ id: '1', displayName: 'Test User', email: null, roles }),
    ),
  )
}

function anonymous() {
  server.use(http.get('/api/v1/access/me', () => new HttpResponse(null, { status: 401 })))
}

async function navigate(path: string) {
  const router = createAppRouter(createMemoryHistory())
  await router.push(path)
  return router.currentRoute.value
}

describe('router guard', () => {
  beforeEach(() => setActivePinia(createPinia()))

  it('redirects an unauthenticated visitor to sign-in, keeping where they were going', async () => {
    anonymous()

    const route = await navigate('/admin/users?page=2')

    expect(route.name).toBe('sign-in')
    expect(route.query.returnUrl).toBe('/admin/users?page=2')
  })

  it('lets a signed-in user through', async () => {
    signedInAs('Sales')

    const route = await navigate('/')

    expect(route.name).toBe('home')
  })

  it('sends a signed-in user without the role to the not-authorised page', async () => {
    signedInAs('ReadOnly')

    const route = await navigate('/admin/users')

    expect(route.name).toBe('not-authorised')
  })

  it('lets an admin open the admin pages', async () => {
    signedInAs('Admin')

    const route = await navigate('/admin/users')

    expect(route.name).toBe('admin-users')
  })

  it('sends a signed-in user away from the sign-in page', async () => {
    signedInAs('Sales')

    const route = await navigate('/sign-in')

    expect(route.name).toBe('home')
  })
})
