import type {
  AdminRole,
  AdminUserDetail,
  CreateAdminUserRequest,
  CreateRoleRequest,
  UpdateAdminUserRequest,
  UpdateRoleRequest,
} from '@/shared/types/administration'

export type UserEditorState = {
  firstName: string
  lastName1: string
  lastName2: string
  identification: string
  birthDate: string
  email: string
  phone: string
  nationality: string
  address: string
  isActive: boolean
  emailConfirmed: boolean
  roles: string[]
}

export type CreateUserState = UserEditorState & {
  password: string
  confirmPassword: string
}

export type RoleEditorState = {
  description: string
  isActive: boolean
  permissionCodes: string[]
}

export type CreateRoleState = RoleEditorState & {
  name: string
}

export const initialCreateUserState: CreateUserState = {
  firstName: '',
  lastName1: '',
  lastName2: '',
  identification: '',
  birthDate: '',
  email: '',
  phone: '',
  nationality: '',
  address: '',
  password: '',
  confirmPassword: '',
  isActive: true,
  emailConfirmed: false,
  roles: [],
}

export const initialCreateRoleState: CreateRoleState = {
  name: '',
  description: '',
  isActive: true,
  permissionCodes: [],
}

export function buildUserEditorState(
  user: AdminUserDetail,
): UserEditorState {
  return {
    firstName: user.firstName,
    lastName1: user.lastName1,
    lastName2: user.lastName2 ?? '',
    identification: user.identification ?? '',
    birthDate: user.birthDate ?? '',
    email: user.email,
    phone: user.phone ?? '',
    nationality: user.nationality ?? '',
    address: user.address ?? '',
    isActive: user.isActive,
    emailConfirmed: user.emailConfirmed,
    roles: [...user.roles],
  }
}

export function buildRoleEditorState(role: AdminRole): RoleEditorState {
  return {
    description: role.description ?? '',
    isActive: role.isActive,
    permissionCodes: [...role.permissionCodes],
  }
}

export function toggleItem(items: string[], value: string) {
  return items.includes(value)
    ? items.filter((item) => item !== value)
    : [...items, value]
}

export function formatModuleName(module: string) {
  return module
    .split('.')
    .map((part) => part.slice(0, 1).toUpperCase() + part.slice(1))
    .join(' ')
}

export function buildCreateUserRequest(
  state: CreateUserState,
): CreateAdminUserRequest {
  return {
    firstName: state.firstName.trim(),
    lastName1: state.lastName1.trim(),
    lastName2: state.lastName2.trim() || null,
    identification: state.identification.trim(),
    birthDate: state.birthDate || null,
    email: state.email.trim(),
    phone: state.phone.trim() || null,
    nationality: state.nationality.trim() || null,
    address: state.address.trim() || null,
    password: state.password,
    confirmPassword: state.confirmPassword,
    isActive: state.isActive,
    emailConfirmed: state.emailConfirmed,
    roles: state.roles,
  }
}

export function buildUpdateUserRequest(
  state: UserEditorState,
): UpdateAdminUserRequest {
  return {
    firstName: state.firstName.trim(),
    lastName1: state.lastName1.trim(),
    lastName2: state.lastName2.trim() || null,
    identification: state.identification.trim(),
    birthDate: state.birthDate || null,
    email: state.email.trim(),
    phone: state.phone.trim() || null,
    nationality: state.nationality.trim() || null,
    address: state.address.trim() || null,
    isActive: state.isActive,
    emailConfirmed: state.emailConfirmed,
    roles: state.roles,
  }
}

export function buildCreateRoleRequest(
  state: CreateRoleState,
): CreateRoleRequest {
  return {
    name: state.name.trim(),
    description: state.description.trim() || null,
    isActive: state.isActive,
    permissionCodes: state.permissionCodes,
  }
}

export function buildUpdateRoleRequest(
  state: RoleEditorState,
): UpdateRoleRequest {
  return {
    description: state.description.trim() || null,
    isActive: state.isActive,
    permissionCodes: state.permissionCodes,
  }
}
