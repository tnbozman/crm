import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it } from 'vitest'
import { server } from '@/test/server'
import { apiSend, ApiError } from './client'

function setCookie(value: string) {
  document.cookie = value
}

describe('apiSend', () => {
  afterEach(() => setCookie('__Host-XSRF-TOKEN=; Max-Age=0; Path=/; Secure'))

  it('sends the X-XSRF-TOKEN header from the antiforgery cookie on mutations', async () => {
    setCookie('__Host-XSRF-TOKEN=token-123; Path=/; Secure')
    let header: string | null = null
    server.use(
      http.post('/api/v1/access/sign-out', ({ request }) => {
        header = request.headers.get('X-XSRF-TOKEN')
        return new HttpResponse(null, { status: 204 })
      }),
    )

    await apiSend('POST', '/api/v1/access/sign-out')

    expect(header).toBe('token-123')
  })

  it('throws an ApiError with the status when the API refuses', async () => {
    server.use(http.post('/api/v1/access/sign-out', () => new HttpResponse(null, { status: 401 })))

    await expect(apiSend('POST', '/api/v1/access/sign-out')).rejects.toEqual(new ApiError(401))
  })
})
