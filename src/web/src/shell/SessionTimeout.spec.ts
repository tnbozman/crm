import { fireEvent, screen } from '@testing-library/vue'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { axeViolations } from '@/test/axe'
import { renderApp, salesUser } from '@/test/render-app'
import { server } from '@/test/server'

const minutes = (n: number) => n * 60_000

describe('session timeout', () => {
  let meCalls: number

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
    meCalls = 0
    server.use(
      http.get('/api/v1/health', () => HttpResponse.json({ status: 'ok' })),
      http.get('/api/v1/access/sign-in-options', () =>
        HttpResponse.json({ providers: [{ name: 'idp', displayName: 'IdP' }], devPersonas: [] }),
      ),
      http.post('/api/v1/access/sign-out', () =>
        HttpResponse.json({ identityProviderSignOutUrl: 'https://idp.example/logout' }),
      ),
    )
  })

  afterEach(() => vi.useRealTimers())

  async function signedIn() {
    const result = await renderApp('/', salesUser)
    server.use(
      http.get('/api/v1/access/me', () => {
        meCalls++
        return HttpResponse.json({ id: '1', email: null, idleTimeoutSeconds: 900, ...salesUser })
      }),
    )
    return result
  }

  it('warns two minutes before the idle timeout', async () => {
    await signedIn()

    await vi.advanceTimersByTimeAsync(minutes(12))
    expect(screen.queryByRole('alertdialog')).toBeNull()
    await vi.advanceTimersByTimeAsync(minutes(1))

    expect(screen.getByRole('alertdialog', { name: 'Session ending soon' })).toBeInTheDocument()
  })

  it('keeps the session when the user chooses to stay signed in', async () => {
    await signedIn()
    await vi.advanceTimersByTimeAsync(minutes(13))

    await fireEvent.click(screen.getByRole('button', { name: 'Stay signed in' }))
    await vi.advanceTimersByTimeAsync(0)

    expect(meCalls).toBe(1)
    expect(screen.queryByRole('alertdialog')).toBeNull()
    await vi.advanceTimersByTimeAsync(minutes(12))
    expect(screen.queryByRole('alertdialog')).toBeNull()
  })

  it('returns to the sign-in page, saying why, when the timeout passes', async () => {
    const { router } = await signedIn()

    await vi.advanceTimersByTimeAsync(minutes(15))

    await vi.waitFor(() => expect(router.currentRoute.value.name).toBe('sign-in'))
    expect(router.currentRoute.value.query.returnUrl).toBe('/')
    expect(
      screen.getByText('Your session ended after 15 minutes without activity.'),
    ).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Main' })).toBeNull()
  })

  it('treats keyboard and pointer activity as use, and renews the server session', async () => {
    await signedIn()

    await vi.advanceTimersByTimeAsync(minutes(10))
    await fireEvent.keyDown(document)
    await vi.advanceTimersByTimeAsync(minutes(10))

    expect(screen.queryByRole('alertdialog')).toBeNull()
    expect(meCalls).toBe(1)
  })

  it('renews the server session at most once a minute however busy the user is', async () => {
    await signedIn()

    await fireEvent.pointerDown(document)
    await vi.advanceTimersByTimeAsync(30_000)
    await fireEvent.keyDown(document)
    expect(meCalls).toBe(0)
    await vi.advanceTimersByTimeAsync(31_000)
    await fireEvent.keyDown(document)
    await fireEvent.pointerDown(document)

    await vi.waitFor(() => expect(meCalls).toBe(1))
    await vi.advanceTimersByTimeAsync(1_000)
    expect(meCalls).toBe(1)
  })

  it('returns to the sign-in page when an API call answers 401', async () => {
    const { router } = await signedIn()
    await vi.advanceTimersByTimeAsync(minutes(2))
    server.use(http.get('/api/v1/access/me', () => new HttpResponse(null, { status: 401 })))

    await fireEvent.keyDown(document)
    await vi.waitFor(() => expect(router.currentRoute.value.name).toBe('sign-in'))
    expect(screen.queryByRole('navigation', { name: 'Main' })).toBeNull()
  })

  it('has no axe violations while warning', async () => {
    await signedIn()
    await vi.advanceTimersByTimeAsync(minutes(13))
    vi.useRealTimers() // axe schedules its own work with timers

    expect(await axeViolations(document.body)).toEqual([])
  })
})
