import { expect, test, type Page } from '@playwright/test'

// Synthetic Keycloak realm personas (.devcontainer/keycloak). The password is published and development only.
const personaPassword = 'Dev_Only_Persona_Passw0rd!'

async function signInThroughKeycloak(page: Page, persona: string) {
  await page.goto('/')
  await expect(page).toHaveURL(/\/sign-in\?returnUrl=(%2F|\/)$/)
  await page.getByRole('link', { name: /Sign in with Keycloak/ }).click()
  await page.getByLabel(/username/i).fill(persona)
  await page.getByLabel('Password', { exact: true }).fill(personaPassword)
  await page.getByRole('button', { name: /sign in/i }).click()
  await expect(page.getByRole('navigation', { name: 'Main' })).toBeVisible()
}

test('an admin signs in through Keycloak and sees the shell with the admin menu', async ({
  page,
}) => {
  await signInThroughKeycloak(page, 'admin')

  await expect(page.getByRole('banner')).toContainText('Ada Admin')
  const nav = page.getByRole('navigation', { name: 'Main' })
  await expect(nav.getByRole('link', { name: 'Home' })).toBeVisible()
  await expect(nav.getByRole('link', { name: 'Users' })).toBeVisible()
})

test('a read-only user does not see the admin menu', async ({ page }) => {
  await signInThroughKeycloak(page, 'readonly')

  await expect(page.getByRole('banner')).toContainText('Reese Readonly')
  await expect(
    page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Users' }),
  ).toHaveCount(0)
  await page.goto('/admin/users')
  await expect(page.getByRole('heading', { name: 'Not authorised' })).toBeVisible()
})

test('sign-out ends the Keycloak session too', async ({ page }) => {
  await signInThroughKeycloak(page, 'sales')

  await page.getByRole('button', { name: 'Sign out' }).click()
  // No ID token is kept, so Keycloak asks to confirm a logout that carries only the client ID.
  await page.getByRole('button', { name: /log ?out/i }).click()

  await expect(page).toHaveURL(/\/sign-in$/)
  await page.getByRole('link', { name: /Sign in with Keycloak/ }).click()
  await expect(page.getByLabel('Password', { exact: true })).toBeVisible() // asked again: no single sign-on session left
})
