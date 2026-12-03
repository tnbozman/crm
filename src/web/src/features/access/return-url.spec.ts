import { describe, expect, it } from 'vitest'
import { localReturnUrl } from './return-url'

describe('localReturnUrl', () => {
  it('keeps a path in this app', () => {
    expect(localReturnUrl('/admin/users?page=2')).toBe('/admin/users?page=2')
  })

  it.each([
    'https://attacker.example/',
    '//attacker.example/',
    '/\\attacker.example/',
    'admin',
    undefined,
    ['/a'],
  ])('replaces %s with the home page', (value) => {
    expect(localReturnUrl(value)).toBe('/')
  })
})
