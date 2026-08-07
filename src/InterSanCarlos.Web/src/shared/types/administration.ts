export type AdminUserSummary = {
  userId: string
  personId: string
  email: string
  fullName: string
  identification: string | null
  isActive: boolean
  isDeleted: boolean
  emailConfirmed: boolean
  createdAtUtc: string
  lastLoginAtUtc: string | null
  activeSessionCount: number
  roles: string[]
}

export type AdminUserPage = {
  items: AdminUserSummary[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export type AdminUserQuery = {
  search: string
  status:
    | 'all'
    | 'active'
    | 'inactive'
    | 'pending_email'
    | 'no_login'
    | 'deleted'
  role: string
  sort: 'name' | 'email' | 'created' | 'last_login'
  direction: 'asc' | 'desc'
  page: number
  pageSize: number
}

export type AdminUserDetail = {
  userId: string
  personId: string
  email: string
  fullName: string
  firstName: string
  lastName1: string
  lastName2: string | null
  identification: string | null
  birthDate: string | null
  phone: string | null
  nationality: string | null
  address: string | null
  isActive: boolean
  isDeleted: boolean
  emailConfirmed: boolean
  createdAtUtc: string
  updatedAtUtc: string | null
  lastLoginAtUtc: string | null
  activeSessionCount: number
  roles: string[]
}

export type CreateAdminUserRequest = {
  firstName: string
  lastName1: string
  lastName2: string | null
  identification: string
  birthDate: string | null
  email: string
  phone: string | null
  nationality: string | null
  address: string | null
  password: string
  confirmPassword: string
  isActive: boolean
  emailConfirmed: boolean
  roles: string[]
}

export type UpdateAdminUserRequest = {
  firstName: string
  lastName1: string
  lastName2: string | null
  identification: string
  birthDate: string | null
  email: string
  phone: string | null
  nationality: string | null
  address: string | null
  isActive: boolean
  emailConfirmed: boolean
  roles: string[]
}

export type AdminRole = {
  roleId: string
  name: string
  description: string | null
  isActive: boolean
  isSystemRole: boolean
  createdAtUtc: string
  permissionCodes: string[]
  assignedUserCount: number
}

export type CreateRoleRequest = {
  name: string
  description: string | null
  isActive: boolean
  permissionCodes: string[]
}

export type UpdateRoleRequest = {
  description: string | null
  isActive: boolean
  permissionCodes: string[]
}

export type PermissionCatalogItem = {
  permissionId: string
  code: string
  module: string
  name: string
  description: string | null
  isActive: boolean
}

export type PermissionGroup = {
  module: string
  permissions: PermissionCatalogItem[]
}

export type AuditEntry = {
  auditLogId: number
  entryId: string
  source: 'administration' | 'authentication'
  action: string
  schemaName: string | null
  tableName: string
  recordId: string | null
  userEmail: string | null
  ipAddressMasked: string | null
  correlationId: string
  occurredAtUtc: string
  oldValuesJson: string | null
  newValuesJson: string | null
  wasSuccessful: boolean | null
  riskScore: number | null
}

export type AuditPage = {
  items: AuditEntry[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export type AuditQuery = {
  search: string
  action: string
  recordId?: string
  source: 'all' | 'administration' | 'authentication'
  dateFrom: string
  dateTo: string
  page: number
  pageSize: number
}
