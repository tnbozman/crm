/** The return URL if it is a path in this app, else "/". Stops /sign-in?returnUrl=//elsewhere being an open redirect. */
export function localReturnUrl(value: unknown): string {
  if (
    typeof value !== 'string' ||
    !value.startsWith('/') ||
    value.startsWith('//') ||
    value.startsWith('/\\')
  ) {
    return '/'
  }
  return value
}
