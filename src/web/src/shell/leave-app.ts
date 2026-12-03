/** Navigates the browser out of the SPA, for example to the identity provider's sign-out page. */
export function leaveApp(url: string) {
  window.location.assign(url)
}
