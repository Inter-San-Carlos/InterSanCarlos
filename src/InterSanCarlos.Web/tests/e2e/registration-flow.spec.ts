import { expect, test, type Page } from '@playwright/test'
import {
  fanUser,
  linkedProviders,
  providers,
  sessions,
} from '../fixtures/auth-fixtures'

async function mockAnonymous(page: Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 401,
      contentType: 'application/json',
      body: JSON.stringify({ title: 'No autenticado' }),
    })
  })

  await page.route('**/api/auth/external/providers', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(providers),
    })
  })
}

async function mockFan(page: Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(fanUser),
    })
  })

  await page.route('**/api/auth/external/logins', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(linkedProviders),
    })
  })

  await page.route('**/api/auth/sessions', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessions),
    })
  })
}

async function preventExternalNavigation(page: Page) {
  await page.route('**/api/auth/external/*/start?*', async (route) => {
    await route.fulfill({ status: 204 })
  })
}

test('registration displays providers and no role selector', async ({ page }) => {
  await mockAnonymous(page)
  await page.goto('/registro')

  await expect(
    page.getByRole('heading', { name: 'Crear cuenta' }),
  ).toBeVisible()
  await expect(
    page.getByRole('button', { name: 'Registrarme con Google' }),
  ).toBeVisible()
  await expect(
    page.getByRole('button', { name: 'Registrarme con Facebook' }),
  ).toBeVisible()
  await expect(page.getByRole('combobox')).toHaveCount(0)
  await expect(page.getByText('super_admin')).toHaveCount(0)
})

for (const provider of ['Google', 'Facebook']) {
  test(`${provider} registration sends register intent`, async ({ page }) => {
    await mockAnonymous(page)
    await preventExternalNavigation(page)
    await page.goto('/registro')

    const requestPromise = page.waitForRequest((request) =>
      request.url().includes(`/api/auth/external/${provider}/start`),
    )

    await page.getByRole('button', {
      name: `Registrarme con ${provider}`,
    }).click()

    const request = await requestPromise
    expect(new URL(request.url()).searchParams.get('intent')).toBe('register')
  })
}

test('login sends login intent', async ({ page }) => {
  await mockAnonymous(page)
  await preventExternalNavigation(page)
  await page.goto('/login')

  const requestPromise = page.waitForRequest((request) =>
    request.url().includes('/api/auth/external/Google/start'),
  )

  await page.getByRole('button', { name: 'Continuar con Google' }).click()

  const request = await requestPromise
  expect(new URL(request.url()).searchParams.get('intent')).toBe('login')
})

test('new external account opens the temporary profile step', async ({ page }) => {
  await mockFan(page)
  await page.goto(
    '/auth/callback?status=success&provider=Google&flow=login&intent=register&created=true',
  )

  await expect(page).toHaveURL(
    /\/registro\/completar-perfil\?provider=Google$/,
  )
  await expect(
    page.getByRole('heading', { name: /Tu acceso est/ }),
  ).toBeVisible()
  await expect(page.getByText('Daniela Vargas')).toBeVisible()
  await expect(page.getByText('Aficionado', { exact: true })).toBeVisible()
})

test('register intent with an existing account only signs in', async ({ page }) => {
  await mockFan(page)
  await page.goto(
    '/auth/callback?status=success&provider=Facebook&flow=login&intent=register&created=false',
  )

  await expect(page).toHaveURL(
    /\/seguridad\?status=existing-account&provider=Facebook$/,
  )
  await expect(
    page.getByText(
      'Ya existia una cuenta vinculada con Facebook. Iniciaste sesion sin crear una cuenta nueva.',
    ),
  ).toBeVisible()
})
