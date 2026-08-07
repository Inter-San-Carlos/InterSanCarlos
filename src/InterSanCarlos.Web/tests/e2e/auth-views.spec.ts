import fs from 'node:fs'
import path from 'node:path'
import { test } from '@playwright/test'
import {
  currentUser,
  linkedProviders,
  providers,
  sessions,
} from '../fixtures/auth-fixtures'

const widths = [
  { name: '390', width: 390, height: 844 },
  { name: '768', width: 768, height: 1024 },
  { name: '1366', width: 1366, height: 768 },
  { name: '1920', width: 1920, height: 1080 },
]

const screenshotsDir = path.join(process.cwd(), 'tests', 'e2e', 'screenshots')
fs.mkdirSync(screenshotsDir, { recursive: true })

async function mockAnonymous(page: import('@playwright/test').Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 401,
      contentType: 'application/json',
      body: JSON.stringify({
        title: 'No autenticado',
      }),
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

async function mockAuthenticated(page: import('@playwright/test').Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(currentUser),
    })
  })

  await page.route('**/api/auth/external/providers', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(providers),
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

for (const viewport of widths) {
  test(`login view ${viewport.name}px`, async ({ page }) => {
    await mockAnonymous(page)
    await page.setViewportSize({
      width: viewport.width,
      height: viewport.height,
    })
    await page.goto('/login')
    await page.screenshot({
      path: path.join(screenshotsDir, `login-${viewport.name}.png`),
      fullPage: true,
    })
  })

  test(`security overview ${viewport.name}px`, async ({ page }) => {
    await mockAuthenticated(page)
    await page.setViewportSize({
      width: viewport.width,
      height: viewport.height,
    })
    await page.goto('/seguridad')
    await page.screenshot({
      path: path.join(screenshotsDir, `security-${viewport.name}.png`),
      fullPage: true,
    })
  })

  test(`registration view ${viewport.name}px`, async ({ page }) => {
    await mockAnonymous(page)
    await page.setViewportSize({
      width: viewport.width,
      height: viewport.height,
    })
    await page.goto('/registro')
    await page.screenshot({
      path: path.join(screenshotsDir, `registration-${viewport.name}.png`),
      fullPage: true,
    })
  })
}
