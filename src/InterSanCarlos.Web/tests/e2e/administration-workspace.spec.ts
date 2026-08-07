import fs from 'node:fs'
import path from 'node:path'
import { expect, test, type Page } from '@playwright/test'

const screenshotsDir = path.join(process.cwd(), 'tests', 'e2e', 'screenshots')
fs.mkdirSync(screenshotsDir, { recursive: true })

const adminUser = {
  userId: '4e7dca7b-5346-4e76-87a5-4d2bf18ea111',
  personId: '10b71746-d4e5-4ab0-bde7-28a69f520222',
  playerId: null,
  email: 'administracion@intersancarlos.com',
  fullName: 'Andrea Solano',
  roles: ['admin_club'],
  permissions: [
    'users.view',
    'users.create',
    'users.update',
    'users.delete',
    'roles.view',
    'roles.create',
    'roles.update',
    'roles.delete',
    'permissions.view',
    'permissions.assign',
    'audit.view',
    'audit.export',
  ],
  currentSessionId: 'a1d24b0d-2e8b-40b8-9ca2-15f0f5f63333',
  sessionExpiresAtUtc: '2026-08-04T00:00:00Z',
}

const users = [
  {
    userId: '10000000-0000-0000-0000-000000000001',
    personId: '20000000-0000-0000-0000-000000000001',
    email: 'maria.rojas@intersancarlos.com',
    fullName: 'Maria Rojas',
    identification: '1-1111-1111',
    isActive: true,
    isDeleted: false,
    emailConfirmed: true,
    createdAtUtc: '2026-07-01T14:00:00Z',
    lastLoginAtUtc: '2026-08-02T17:40:00Z',
    activeSessionCount: 2,
    roles: ['coach'],
  },
  {
    userId: '10000000-0000-0000-0000-000000000002',
    personId: '20000000-0000-0000-0000-000000000002',
    email: 'carlos.mora@intersancarlos.com',
    fullName: 'Carlos Mora',
    identification: '2-2222-2222',
    isActive: true,
    isDeleted: false,
    emailConfirmed: false,
    createdAtUtc: '2026-07-28T14:00:00Z',
    lastLoginAtUtc: null,
    activeSessionCount: 0,
    roles: ['medical_staff'],
  },
  {
    userId: '10000000-0000-0000-0000-000000000003',
    personId: '20000000-0000-0000-0000-000000000003',
    email: 'lucia.vargas@intersancarlos.com',
    fullName: 'Lucia Vargas',
    identification: '3-3333-3333',
    isActive: false,
    isDeleted: false,
    emailConfirmed: true,
    createdAtUtc: '2026-06-15T14:00:00Z',
    lastLoginAtUtc: '2026-07-20T11:15:00Z',
    activeSessionCount: 0,
    roles: ['scout'],
  },
]

const roles = [
  {
    roleId: '30000000-0000-0000-0000-000000000001',
    name: 'admin_club',
    description: 'Gestion integral de la operacion del club.',
    isActive: true,
    isSystemRole: true,
    createdAtUtc: '2026-01-10T12:00:00Z',
    permissionCodes: ['users.view', 'users.update', 'audit.view'],
    assignedUserCount: 7,
  },
  {
    roleId: '30000000-0000-0000-0000-000000000002',
    name: 'coach',
    description: 'Gestion deportiva de su equipo asignado.',
    isActive: true,
    isSystemRole: false,
    createdAtUtc: '2026-01-10T12:00:00Z',
    permissionCodes: ['players.view', 'trainings.view'],
    assignedUserCount: 34,
  },
  {
    roleId: '30000000-0000-0000-0000-000000000003',
    name: 'medical_staff',
    description: 'Seguimiento clinico y disponibilidad deportiva.',
    isActive: true,
    isSystemRole: false,
    createdAtUtc: '2026-01-10T12:00:00Z',
    permissionCodes: ['players.view', 'injuries.view'],
    assignedUserCount: 5,
  },
  {
    roleId: '30000000-0000-0000-0000-000000000004',
    name: 'coordinador_escuela',
    description: 'Coordinacion operativa sin usuarios asignados.',
    isActive: true,
    isSystemRole: false,
    createdAtUtc: '2026-07-20T12:00:00Z',
    permissionCodes: ['users.view'],
    assignedUserCount: 0,
  },
]

const permissionGroups = [
  {
    module: 'users',
    permissions: [
      {
        permissionId: '40000000-0000-0000-0000-000000000001',
        code: 'users.view',
        module: 'users',
        name: 'Ver usuarios',
        description: 'Consultar el directorio de acceso.',
        isActive: true,
      },
      {
        permissionId: '40000000-0000-0000-0000-000000000002',
        code: 'users.update',
        module: 'users',
        name: 'Actualizar usuarios',
        description: 'Modificar datos y acceso.',
        isActive: true,
      },
    ],
  },
  {
    module: 'players',
    permissions: [
      {
        permissionId: '40000000-0000-0000-0000-000000000003',
        code: 'players.view',
        module: 'players',
        name: 'Ver jugadores',
        description: 'Consultar perfiles deportivos.',
        isActive: true,
      },
    ],
  },
]

const auditEntries = [
  {
    auditLogId: 801,
    entryId: 'administration:801',
    source: 'administration',
    action: 'UpdateUser',
    schemaName: 'auth',
    tableName: 'Users',
    recordId: users[0].userId,
    userEmail: 'administracion@intersancarlos.com',
    ipAddressMasked: '190.10.x.x',
    correlationId: 'trace-administracion-801',
    occurredAtUtc: '2026-08-02T18:00:00Z',
    oldValuesJson: JSON.stringify({ emailConfirmed: false, roles: ['coach'] }),
    newValuesJson: JSON.stringify({
      emailConfirmed: true,
      roles: ['coach', 'admin_club'],
    }),
    wasSuccessful: null,
    riskScore: null,
  },
  {
    auditLogId: 800,
    entryId: 'administration:800',
    source: 'administration',
    action: 'CreateUser',
    schemaName: 'auth',
    tableName: 'Users',
    recordId: users[1].userId,
    userEmail: 'administracion@intersancarlos.com',
    ipAddressMasked: '190.10.x.x',
    correlationId: 'trace-administracion-800',
    occurredAtUtc: '2026-08-01T16:30:00Z',
    oldValuesJson: null,
    newValuesJson: JSON.stringify({ email: users[1].email, isActive: true }),
    wasSuccessful: null,
    riskScore: null,
  },
  {
    auditLogId: -799,
    entryId: 'authentication:799',
    source: 'authentication',
    action: 'LoginSucceeded',
    schemaName: 'Security',
    tableName: 'AuthenticationEvents',
    recordId: users[0].userId,
    userEmail: users[0].email,
    ipAddressMasked: '190.10.x.x',
    correlationId: 'trace-login-799',
    occurredAtUtc: '2026-08-01T14:15:00Z',
    oldValuesJson: null,
    newValuesJson: JSON.stringify({ wasSuccessful: true, riskScore: 8 }),
    wasSuccessful: true,
    riskScore: 8,
  },
]

function detailForUser(userId: string) {
  const user = users.find((candidate) => candidate.userId === userId) ?? users[0]

  return {
    ...user,
    firstName: user.fullName.split(' ')[0],
    lastName1: user.fullName.split(' ')[1],
    lastName2: null,
    birthDate: '1992-05-12',
    phone: '8888-0000',
    nationality: 'Costarricense',
    address: 'Ciudad Quesada, San Carlos',
    updatedAtUtc: '2026-08-02T18:00:00Z',
  }
}

async function mockAdministration(page: Page) {
  await page.route('**/api/auth/**', async (route) => {
    const pathname = new URL(route.request().url()).pathname

    if (pathname === '/api/auth/me') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(adminUser),
      })
      return
    }

    if (pathname === '/api/auth/csrf-token') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ token: 'csrf-test', headerName: 'X-CSRF-TOKEN' }),
      })
      return
    }

    await route.fulfill({ status: 404, body: '{}' })
  })

  await page.route('**/api/admin/**', async (route) => {
    const url = new URL(route.request().url())
    const { pathname, searchParams } = url

    if (pathname === '/api/admin/users/search') {
      const search = searchParams.get('search')?.toLowerCase() ?? ''
      const filtered = search
        ? users.filter((user) =>
            `${user.fullName} ${user.email} ${user.identification}`
              .toLowerCase()
              .includes(search),
          )
        : users
      const totalCount = search ? filtered.length : 284

      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items: filtered,
          totalCount,
          page: Number(searchParams.get('page') ?? 1),
          pageSize: Number(searchParams.get('pageSize') ?? 25),
          totalPages: search ? 1 : 12,
        }),
      })
      return
    }

    if (pathname === '/api/admin/roles') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(roles),
      })
      return
    }

    if (pathname.startsWith('/api/admin/roles/') && route.request().method() === 'DELETE') {
      await route.fulfill({ status: 204, body: '' })
      return
    }

    if (pathname.startsWith('/api/admin/roles/') && route.request().method() === 'PUT') {
      const role = roles.find((candidate) => pathname.endsWith(candidate.roleId)) ?? roles[1]
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(role),
      })
      return
    }

    if (pathname === '/api/admin/permissions') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(permissionGroups),
      })
      return
    }

    if (pathname === '/api/admin/audit/export') {
      await route.fulfill({
        status: 200,
        contentType: 'text/csv; charset=utf-8',
        headers: {
          'Content-Disposition': 'attachment; filename="auditoria-isc-test.csv"',
        },
        body: 'Fecha UTC,Origen,Accion\n2026-08-01,authentication,LoginSucceeded',
      })
      return
    }

    if (pathname === '/api/admin/audit') {
      const recordId = searchParams.get('recordId')
      const items = recordId
        ? auditEntries.filter((entry) => entry.recordId === recordId)
        : auditEntries

      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items,
          totalCount: items.length,
          page: Number(searchParams.get('page') ?? 1),
          pageSize: Number(searchParams.get('pageSize') ?? 25),
          totalPages: 1,
        }),
      })
      return
    }

    const userMatch = pathname.match(/^\/api\/admin\/users\/([^/]+)$/)
    if (userMatch) {
      if (route.request().method() === 'DELETE') {
        await route.fulfill({ status: 204, body: '' })
        return
      }

      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(detailForUser(userMatch[1])),
      })
      return
    }

    await route.fulfill({ status: 404, body: '{}' })
  })
}

for (const viewport of [
  { name: '390', width: 390, height: 844 },
  { name: '768', width: 768, height: 1024 },
  { name: '1366', width: 1366, height: 768 },
  { name: '1920', width: 1920, height: 1080 },
]) {
  test(`administration directory ${viewport.name}px`, async ({ page }) => {
    await mockAdministration(page)
    await page.setViewportSize(viewport)
    await page.goto('/seguridad/administracion?view=users')

    await expect(page.getByRole('heading', { name: 'Directorio de acceso' })).toBeVisible()
    await expect(page.getByText('284 usuarios')).toBeVisible()
    await page.screenshot({
      path: path.join(screenshotsDir, `administration-users-${viewport.name}.png`),
      fullPage: true,
    })
  })
}

test('filters users and opens traceable activity on demand', async ({ page }) => {
  await mockAdministration(page)
  await page.setViewportSize({ width: 1366, height: 768 })
  await page.goto('/seguridad/administracion?view=users')

  await page.getByRole('searchbox', { name: 'Buscar' }).fill('maria')
  await expect(page.getByText('1 usuario')).toBeVisible()
  await expect(page.getByText('Carlos Mora')).toBeHidden()
  await page.getByRole('button', { name: 'Ver perfil' }).click()

  const dialog = page.getByRole('dialog', { name: 'Maria Rojas' })
  await expect(dialog).toBeVisible()
  await dialog.getByRole('tab', { name: 'Actividad' }).click()
  await expect(dialog.getByText('Usuario actualizado')).toBeVisible()
  await dialog.getByText('Usuario actualizado').click()
  await expect(dialog.getByText('trace-administracion-801')).toBeVisible()
  await page.screenshot({
    path: path.join(screenshotsDir, 'administration-user-detail-1366.png'),
    fullPage: true,
  })
})

test('navigates between role impact and audit workspaces', async ({ page }) => {
  await mockAdministration(page)
  await page.setViewportSize({ width: 1366, height: 768 })
  await page.goto('/seguridad/administracion?view=users')

  await page.getByRole('button', { name: /^Roles/ }).click()
  await expect(page).toHaveURL(/view=roles/)
  await expect(page.getByRole('heading', { name: 'Modelos de acceso' })).toBeVisible()
  await page.getByRole('button', { name: /Entrenador/ }).click()
  const roleImpact = page.locator('.ops-role-impact')
  await expect(roleImpact.getByText('34')).toBeVisible()
  await expect(roleImpact.getByText('personas afectadas')).toBeVisible()
  await page.screenshot({
    path: path.join(screenshotsDir, 'administration-roles-1366.png'),
    fullPage: true,
  })

  await page.getByRole('button', { name: /^Auditoria/ }).click()
  await expect(page).toHaveURL(/view=audit/)
  await expect(
    page.getByRole('heading', { name: 'Trazabilidad administrativa' }),
  ).toBeVisible()
  await expect(page.getByText('3 eventos')).toBeVisible()
  await expect(
    page.locator('.ops-audit-timeline').getByText('Inicio de sesion exitoso'),
  ).toBeVisible()
  await page.screenshot({
    path: path.join(screenshotsDir, 'administration-audit-1366.png'),
    fullPage: true,
  })
})

test('updates, deactivates and deletes custom roles safely', async ({ page }) => {
  await mockAdministration(page)
  await page.goto('/seguridad/administracion?view=roles')

  await page.getByRole('button', { name: /Entrenador/ }).click()
  const activeRole = page.getByRole('checkbox', { name: 'Rol activo' })
  await expect(activeRole).toBeEnabled()
  await activeRole.uncheck()
  const updateRequest = page.waitForRequest(
    (request) =>
      request.method() === 'PUT' && request.url().includes(roles[1].roleId),
  )
  await page.getByRole('button', { name: 'Guardar rol' }).click()
  await updateRequest

  await page.getByRole('button', { name: /coordinador_escuela/i }).click()
  const permissionGroup = page.locator('.ops-permission-group').filter({
    hasText: 'Users',
  })
  await expect(permissionGroup).toHaveAttribute('open', '')
  page.once('dialog', (dialog) => dialog.accept())
  const deleteRequest = page.waitForRequest(
    (request) =>
      request.method() === 'DELETE' && request.url().includes(roles[3].roleId),
  )
  await page.getByRole('button', { name: 'Eliminar rol' }).click()
  await deleteRequest
  await expect(page.getByText('Rol eliminado correctamente.')).toBeVisible()
})

test('exports filtered audit and deletes a user with confirmation', async ({
  page,
}) => {
  await mockAdministration(page)
  await page.goto('/seguridad/administracion?view=audit')

  await page.getByLabel('Origen').selectOption('authentication')
  const downloadPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Exportar CSV' }).click()
  const download = await downloadPromise
  expect(download.suggestedFilename()).toBe('auditoria-isc-test.csv')

  await page.getByRole('button', { name: /^Usuarios/ }).click()
  await page.getByRole('searchbox', { name: 'Buscar' }).fill('maria')
  await expect(page.getByText('1 usuario')).toBeVisible()
  await page.getByRole('button', { name: 'Ver perfil' }).click()
  const dialog = page.getByRole('dialog', { name: 'Maria Rojas' })
  await dialog.getByRole('tab', { name: 'Acceso' }).click()
  page.once('dialog', (confirmation) => confirmation.accept())
  const deleteRequest = page.waitForRequest(
    (request) =>
      request.method() === 'DELETE' && request.url().includes(users[0].userId),
  )
  await dialog.getByRole('button', { name: 'Eliminar usuario' }).click()
  await deleteRequest
  await expect(page.getByText('Usuario eliminado y sesiones revocadas.')).toBeVisible()
})
