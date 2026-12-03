import type { paths } from './schema'

/** Paths in the generated OpenAPI types that support GET. */
export type GetPath = {
  [P in keyof paths]: paths[P] extends { get: object } ? P : never
}[keyof paths]

/** The JSON body of a 200 response for a GET path, taken from the generated types. */
export type GetResponse<P extends GetPath> = paths[P] extends {
  get: { responses: { 200: { content: { 'application/json': infer Body } } } }
}
  ? Body
  : never

/** The JSON body of a 200 response for a POST path, taken from the generated types. */
export type PostResponse<P extends keyof paths> = paths[P] extends {
  post: { responses: { 200: { content: { 'application/json': infer Body } } } }
}
  ? Body
  : never

/** Thrown when the API answers with a non-success status. */
export class ApiError extends Error {
  constructor(readonly status: number) {
    super(`API request failed with status ${status}`)
    this.name = 'ApiError'
  }
}

type UnauthorizedHandler = () => void
const unauthorizedHandlers = new Set<UnauthorizedHandler>()

/** Calls `handler` whenever the API answers 401, for example after the session's idle timeout. Returns an unsubscribe. */
export function onUnauthorized(handler: UnauthorizedHandler): () => void {
  unauthorizedHandlers.add(handler)
  return () => unauthorizedHandlers.delete(handler)
}

function fail(status: number): never {
  if (status === 401) {
    unauthorizedHandlers.forEach((handler) => handler())
  }
  throw new ApiError(status)
}

/** Typed GET against the CRM API. Paths and response bodies come from the generated OpenAPI types. */
export async function apiFetch<P extends GetPath>(path: P): Promise<GetResponse<P>> {
  const response = await fetch(new URL(path, window.location.origin), {
    headers: { Accept: 'application/json' },
  })
  if (!response.ok) {
    fail(response.status)
  }
  return (await response.json()) as GetResponse<P>
}

/** HTTP methods that change state. The host requires the antiforgery token on these (S1-8). */
export type MutationMethod = 'POST' | 'PUT' | 'PATCH' | 'DELETE'

/** Paths in the generated OpenAPI types that support the given mutation method. */
export type MutationPath<M extends MutationMethod> = {
  [P in keyof paths]: paths[P] extends Record<Lowercase<M>, object> ? P : never
}[keyof paths]

/** The cookie the host sets on safe /api responses; the SPA echoes it in {@link antiforgeryHeader}. */
export const antiforgeryCookie = '__Host-XSRF-TOKEN'
export const antiforgeryHeader = 'X-XSRF-TOKEN'

function readCookie(name: string): string | undefined {
  const prefix = `${name}=`
  const entry = document.cookie.split('; ').find((c) => c.startsWith(prefix))
  return entry === undefined ? undefined : decodeURIComponent(entry.slice(prefix.length))
}

/**
 * Typed state-changing call against the CRM API. Sends the antiforgery token from the cookie, as the host requires
 * for requests authenticated by the session cookie. Returns the JSON body, or undefined for 204 No Content.
 */
export function apiSend<M extends MutationMethod>(
  method: M,
  path: MutationPath<M>,
  body?: unknown,
): Promise<unknown> {
  return send(method, path, body)
}

/**
 * The Development-only dev login (S1-7). The host removes that endpoint unless dev login is on, so it is not in the
 * OpenAPI document and has no generated type.
 */
export async function devSignIn(persona: string): Promise<void> {
  await send('POST', `/api/v1/access/dev-sign-in/${encodeURIComponent(persona)}`)
}

async function send(method: MutationMethod, path: string, body?: unknown): Promise<unknown> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  const token = readCookie(antiforgeryCookie)
  if (token !== undefined) {
    headers[antiforgeryHeader] = token
  }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }
  const response = await fetch(new URL(path, window.location.origin), {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (!response.ok) {
    fail(response.status)
  }
  return response.status === 204 ? undefined : await response.json()
}
