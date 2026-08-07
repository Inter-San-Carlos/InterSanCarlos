import fs from 'node:fs'
import path from 'node:path'
import { expect, test, type Page } from '@playwright/test'
import {
  currentUser,
  linkedProviders,
  providers,
  sessions,
} from '../fixtures/auth-fixtures'

const screenshotsDir = path.join(process.cwd(), 'tests', 'e2e', 'screenshots')
fs.mkdirSync(screenshotsDir, { recursive: true })

async function mockAuthenticated(page: Page) {
  const responses = new Map([
    ['/api/auth/me', currentUser],
    ['/api/auth/external/providers', providers],
    ['/api/auth/external/logins', linkedProviders],
    ['/api/auth/sessions', sessions],
  ])

  await page.route('**/api/auth/**', async (route) => {
    const pathname = new URL(route.request().url()).pathname
    const response = responses.get(pathname)

    if (response) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(response),
      })
      return
    }

    await route.continue()
  })
}

test('desktop sidebar collapses without losing accessible navigation', async ({
  page,
}) => {
  await mockAuthenticated(page)
  await page.setViewportSize({ width: 1366, height: 768 })
  await page.goto('/seguridad')

  const collapseButton = page.getByRole('button', { name: 'Contraer menu' })
  await expect(collapseButton).toHaveAttribute('aria-expanded', 'true')
  await collapseButton.click()

  await expect(
    page.locator('.app-sidebar--desktop .app-sidebar__collapse'),
  ).toHaveAttribute('aria-expanded', 'false')
  await expect(
    page.locator('.app-sidebar--desktop').getByRole('link', { name: 'Mi perfil' }),
  ).toBeVisible()
})

test('command palette supports keyboard search and navigation', async ({
  page,
}) => {
  await mockAuthenticated(page)
  await page.setViewportSize({ width: 1366, height: 768 })
  await page.goto('/seguridad')

  await expect(
    page.getByRole('button', { name: 'Abrir paleta de comandos' }),
  ).toBeVisible()
  await page.keyboard.press('Control+k')
  const dialog = page.getByRole('dialog', { name: 'Ir a una seccion' })
  await expect(dialog).toBeVisible()
  await page.waitForTimeout(250)
  await page.screenshot({
    path: path.join(screenshotsDir, 'command-palette-1366.png'),
  })

  await dialog.getByRole('searchbox', { name: 'Buscar seccion' }).fill('perfil')
  await page.keyboard.press('Enter')

  await expect(page).toHaveURL(/\/seguridad$/)
  await expect(dialog).toBeHidden()
})

test('mobile navigation traps focus and closes with Escape', async ({ page }) => {
  await mockAuthenticated(page)
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/seguridad')

  const openButton = page.getByRole('button', { name: 'Abrir navegacion' })
  await openButton.click()

  const drawer = page.getByRole('dialog', { name: 'Navegacion principal' })
  await expect(drawer).toBeVisible()
  await expect(
    drawer.getByRole('button', { name: 'Cerrar navegacion' }),
  ).toBeFocused()
  await page.waitForTimeout(250)
  await page.screenshot({
    path: path.join(screenshotsDir, 'mobile-drawer-390.png'),
  })

  await page.keyboard.press('Escape')
  await expect(drawer).toBeHidden()
  await expect(openButton).toBeFocused()
})

test('user menu is keyboard dismissible', async ({ page }) => {
  await mockAuthenticated(page)
  await page.goto('/seguridad')

  const userButton = page.getByRole('button', { name: 'Menu de usuario' })
  await userButton.click()
  await expect(page.getByRole('menu', { name: 'Menu de usuario' })).toBeVisible()

  await page.keyboard.press('Escape')
  await expect(page.getByRole('menu', { name: 'Menu de usuario' })).toBeHidden()
  await expect(userButton).toBeFocused()
})
