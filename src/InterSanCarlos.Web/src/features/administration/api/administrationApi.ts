import {
  getErrorMessage,
  requestBlob,
  requestJson,
  requestVoid,
} from '@/shared/api/http'
import type {
  AdminRole,
  AdminUserPage,
  AdminUserQuery,
  AdminUserDetail,
  AuditEntry,
  AuditPage,
  AuditQuery,
  CreateAdminUserRequest,
  CreateRoleRequest,
  PermissionGroup,
  UpdateAdminUserRequest,
  UpdateRoleRequest,
} from '@/shared/types/administration'
import type { CsrfTokenResponse } from '@/shared/types/auth'

async function getCsrfToken() {
  return requestJson<CsrfTokenResponse>('/api/auth/csrf-token')
}

async function withCsrf(
  init: RequestInit,
  contentType?: string,
): Promise<RequestInit> {
  const csrf = await getCsrfToken()
  const headers = new Headers(init.headers)

  headers.set('Accept', 'application/json')
  headers.set(csrf.headerName, csrf.token)

  if (contentType) {
    headers.set('Content-Type', contentType)
  }

  return {
    ...init,
    headers,
  }
}

export async function fetchAdminUsers(query: AdminUserQuery) {
  const searchParams = new URLSearchParams({
    search: query.search,
    status: query.status,
    role: query.role,
    sort: query.sort,
    direction: query.direction,
    page: String(query.page),
    pageSize: String(query.pageSize),
  })

  return requestJson<AdminUserPage>(
    `/api/admin/users/search?${searchParams.toString()}`,
  )
}

export async function fetchAdminUser(userId: string) {
  return requestJson<AdminUserDetail>(`/api/admin/users/${userId}`)
}

export async function createAdminUser(request: CreateAdminUserRequest) {
  const init = await withCsrf(
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<AdminUserDetail>('/api/admin/users', init)
}

export async function updateAdminUser(
  userId: string,
  request: UpdateAdminUserRequest,
) {
  const init = await withCsrf(
    {
      method: 'PUT',
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<AdminUserDetail>(`/api/admin/users/${userId}`, init)
}

export async function deleteAdminUser(userId: string) {
  const init = await withCsrf({ method: 'DELETE' })
  return requestVoid(`/api/admin/users/${userId}`, init)
}

export async function fetchAdminRoles() {
  return requestJson<AdminRole[]>('/api/admin/roles')
}

export async function createAdminRole(request: CreateRoleRequest) {
  const init = await withCsrf(
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<AdminRole>('/api/admin/roles', init)
}

export async function updateAdminRole(
  roleId: string,
  request: UpdateRoleRequest,
) {
  const init = await withCsrf(
    {
      method: 'PUT',
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<AdminRole>(`/api/admin/roles/${roleId}`, init)
}

export async function deleteAdminRole(roleId: string) {
  const init = await withCsrf({ method: 'DELETE' })
  return requestVoid(`/api/admin/roles/${roleId}`, init)
}

export async function fetchPermissionCatalog() {
  return requestJson<PermissionGroup[]>('/api/admin/permissions')
}

export async function fetchRecentAuditEntries() {
  return requestJson<AuditEntry[]>('/api/admin/audit/recent?take=40')
}

export async function fetchAuditEntries(query: AuditQuery) {
  const searchParams = new URLSearchParams({
    search: query.search,
    action: query.action,
    source: query.source,
    dateFrom: query.dateFrom,
    dateTo: query.dateTo,
    page: String(query.page),
    pageSize: String(query.pageSize),
  })

  if (query.recordId) {
    searchParams.set('recordId', query.recordId)
  }

  return requestJson<AuditPage>(
    `/api/admin/audit?${searchParams.toString()}`,
  )
}

export async function exportAuditEntries(query: AuditQuery) {
  const searchParams = new URLSearchParams({
    search: query.search,
    action: query.action,
    source: query.source,
    dateFrom: query.dateFrom,
    dateTo: query.dateTo,
  })

  if (query.recordId) {
    searchParams.set('recordId', query.recordId)
  }

  return requestBlob(`/api/admin/audit/export?${searchParams.toString()}`)
}

export { getErrorMessage }
