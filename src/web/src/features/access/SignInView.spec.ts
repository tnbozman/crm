import { fireEvent, screen, waitFor } from '@testing-library/vue'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { renderApp, useSession } from '@/test/render-app'
import { server } from '@/test/server'

function signInOptions(
  devPersonas: { username: string; displayName: string; role: string }[] = [],
) {
  server.use(
    http.get('/api/v1/access/sign-in-options', () =>
      HttpResponse.json({
        providers: [{ name: 'keycloak-oidc', displayName: 'Keycloak (development)' }],
        devPersonas,
      }),
    ),
    http.get('/api/v1/health', () => HttpResponse.json({ status: 'ok' })),
  )
}

describe('SignInView', () => {
  it('links each identity provider to its sign-in path with the return URL', async () => {
    signInOptions()

    await renderApp('/sign-in?returnUrl=/admin/users', null)

    const link = await screen.findByRole('link', { name: 'Sign in with Keycloak (development)' })
    expect(link).toHaveAttribute(
      'href',
      '/api/v1/access/sign-in/keycloak-oidc?returnUrl=%2Fadmin%2Fusers',
    )
  })

  it('ignores a return URL outside the app', async () => {
    signInOptions()

    await renderApp('/sign-in?returnUrl=//attacker.example/', null)

    const link = await screen.findByRole('link', { name: 'Sign in with Keycloak (development)' })
    expect(link).toHaveAttribute('href', '/api/v1/access/sign-in/keycloak-oidc?returnUrl=%2F')
  })

  it('signs in as a development persona and goes to the return URL', async () => {
    signInOptions([{ username: 'admin', displayName: 'Ada Admin', role: 'Admin' }])
    server.use(
      http.post('/api/v1/access/dev-sign-in/admin', () => {
        useSession({ displayName: 'Ada Admin', roles: ['Admin'] })
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const { router } = await renderApp('/sign-in?returnUrl=/admin/users', null)

    await fireEvent.click(await screen.findByRole('button', { name: /Ada Admin/ }))

    await waitFor(() => expect(router.currentRoute.value.name).toBe('admin-users'))
  })

  it('offers no personas when dev login is off', async () => {
    signInOptions()

    await renderApp('/sign-in', null)

    await screen.findByRole('link', { name: 'Sign in with Keycloak (development)' })
    expect(screen.queryByRole('button', { name: /Ada Admin/ })).toBeNull()
  })

  it('has no axe violations', async () => {
    signInOptions([{ username: 'admin', displayName: 'Ada Admin', role: 'Admin' }])

    const { container } = await renderApp('/sign-in', null)
    await screen.findByRole('button', { name: /Ada Admin/ })

    expect(await axeViolations(container)).toEqual([])
  })
})
