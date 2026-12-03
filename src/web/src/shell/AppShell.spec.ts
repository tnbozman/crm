import { fireEvent, screen, waitFor, within } from '@testing-library/vue'
import { http, HttpResponse } from 'msw'
import { beforeEach, describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { renderApp } from '@/test/render-app'
import { server } from '@/test/server'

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
        return new HttpResponse(null, { status: 204 })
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
