import { http, HttpResponse } from 'msw'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it } from 'vitest'
import { server } from '@/test/server'
import { useSessionStore } from './session-store'

const sam = {
  id: '0b6f4c51-8d62-4a8e-9a43-0f0d2c6c1a01',
  displayName: 'Sam Sales',
  email: 'sales@crm.example',
  roles: ['Sales'],
}

describe('session store', () => {
  beforeEach(() => setActivePinia(createPinia()))

  it('loads the signed-in user from /me and exposes their roles', async () => {
    server.use(http.get('/api/v1/access/me', () => HttpResponse.json(sam)))
    const session = useSessionStore()

    await session.load()

    expect(session.status).toBe('signed-in')
    expect(session.user?.displayName).toBe('Sam Sales')
    expect(session.hasRole('Sales')).toBe(true)
    expect(session.hasRole('Admin')).toBe(false)
  })

  it('is anonymous when /me answers 401', async () => {
    server.use(http.get('/api/v1/access/me', () => new HttpResponse(null, { status: 401 })))
    const session = useSessionStore()

    await session.load()

    expect(session.status).toBe('anonymous')
    expect(session.user).toBeUndefined()
  })

  it('loads only once until the session changes', async () => {
    let calls = 0
    server.use(
      http.get('/api/v1/access/me', () => {
        calls++
        return HttpResponse.json(sam)
      }),
    )
    const session = useSessionStore()

    await Promise.all([session.ensureLoaded(), session.ensureLoaded()])
    await session.ensureLoaded()

    expect(calls).toBe(1)
  })

  it('signs out through the API and becomes anonymous', async () => {
    let signedOut = false
    server.use(
      http.get('/api/v1/access/me', () => HttpResponse.json(sam)),
      http.post('/api/v1/access/sign-out', () => {
        signedOut = true
        return HttpResponse.json({ identityProviderSignOutUrl: null })
      }),
    )
    const session = useSessionStore()
    await session.load()

    await session.signOut()

    expect(signedOut).toBe(true)
    expect(session.status).toBe('anonymous')
    expect(session.hasRole('Sales')).toBe(false)
  })

  it('returns the identity provider sign-out URL when the API gives one', async () => {
    server.use(
      http.get('/api/v1/access/me', () => HttpResponse.json(sam)),
      http.post('/api/v1/access/sign-out', () =>
        HttpResponse.json({ identityProviderSignOutUrl: 'https://idp.example/logout?state=x' }),
      ),
    )
    const session = useSessionStore()
    await session.load()

    expect(await session.signOut()).toBe('https://idp.example/logout?state=x')
    expect(session.status).toBe('anonymous')
  })
})
