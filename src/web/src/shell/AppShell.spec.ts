import { fireEvent, screen, waitFor, within } from '@testing-library/vue'
import { http, HttpResponse } from 'msw'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { leaveApp } from '@/shell/leave-app'
import { axeViolations } from '@/test/axe'
import { renderApp } from '@/test/render-app'
import { server } from '@/test/server'

vi.mock('@/shell/leave-app', () => ({ leaveApp: vi.fn() }))

const admin = { displayName: 'Ada Admin', roles: ['Admin'] }
const readOnly = { displayName: 'Reese Readonly', roles: ['ReadOnly'] }

describe('app shell', () => {
  beforeEach(() =>
    server.use(http.get('/api/v1/health', () => HttpResponse.json({ status: 'ok' }))),
  )

  it('hides navigation items when the user lacks their role', async () => {
    await renderApp('/', readOnly)

    const nav = screen.getByRole('navigation', { name: 'Main' })
    expect(within(nav).getByRole('link', { name: 'Home' })).toBeInTheDocument()
    expect(within(nav).queryByRole('link', { name: 'Users' })).toBeNull()
  })

  it('shows the admin items to an admin', async () => {
    await renderApp('/', admin)

    const nav = screen.getByRole('navigation', { name: 'Main' })
    expect(within(nav).getByRole('link', { name: 'Users' })).toHaveAttribute('href', '/admin/users')
  })

  it('shows who is signed in', async () => {
    await renderApp('/', admin)

    expect(screen.getByRole('banner')).toHaveTextContent('Ada Admin')
  })

  it('signs out and returns to the sign-in page', async () => {
    let signedOut = false
    server.use(
      http.post('/api/v1/access/sign-out', () => {
        signedOut = true
        return HttpResponse.json({ identityProviderSignOutUrl: null })
      }),
      http.get('/api/v1/access/sign-in-options', () =>
        HttpResponse.json({ providers: [{ name: 'idp', displayName: 'IdP' }], devPersonas: [] }),
      ),
    )
    const { router } = await renderApp('/', admin)

    await fireEvent.click(screen.getByRole('button', { name: 'Sign out' }))

    await waitFor(() => expect(router.currentRoute.value.name).toBe('sign-in'))
    await screen.findByRole('link', { name: 'Sign in with IdP' })
    expect(signedOut).toBe(true)
    expect(screen.queryByRole('navigation', { name: 'Main' })).toBeNull()
  })

  it('sends the browser to the identity provider to end its session too', async () => {
    server.use(
      http.post('/api/v1/access/sign-out', () =>
        HttpResponse.json({ identityProviderSignOutUrl: 'https://idp.example/logout?state=x' }),
      ),
    )
    await renderApp('/', admin)

    await fireEvent.click(screen.getByRole('button', { name: 'Sign out' }))

    await waitFor(() => expect(leaveApp).toHaveBeenCalledWith('https://idp.example/logout?state=x'))
  })

  it('shows no navigation or user menu to an anonymous visitor', async () => {
    server.use(
      http.get('/api/v1/access/sign-in-options', () =>
        HttpResponse.json({ providers: [{ name: 'idp', displayName: 'IdP' }], devPersonas: [] }),
      ),
    )

    await renderApp('/', null)
    await screen.findByRole('link', { name: 'Sign in with IdP' })

    expect(screen.queryByRole('navigation', { name: 'Main' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Sign out' })).toBeNull()
  })

  it('has no axe violations when signed in', async () => {
    const { container } = await renderApp('/', admin)
    await screen.findByText('API status: ok')

    expect(await axeViolations(container)).toEqual([])
  })
})
