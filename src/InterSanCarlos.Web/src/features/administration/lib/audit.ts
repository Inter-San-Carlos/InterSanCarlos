const actionLabels: Record<string, string> = {
  CreateUser: 'Usuario creado',
  UpdateUser: 'Usuario actualizado',
  DeleteUser: 'Usuario eliminado',
  CreateRole: 'Rol creado',
  UpdateRole: 'Rol actualizado',
  DeleteRole: 'Rol eliminado',
  Login: 'Inicio de sesion',
  Logout: 'Cierre de sesion',
  RevokeSession: 'Sesion revocada',
  SessionRevoked: 'Sesion revocada',
  LoginSucceeded: 'Inicio de sesion exitoso',
  LoginFailed: 'Inicio de sesion fallido',
  AccountLocked: 'Cuenta bloqueada',
  MfaChallenge: 'Validacion MFA solicitada',
  ExternalLoginSucceeded: 'Acceso externo exitoso',
  ExternalLoginFailed: 'Acceso externo fallido',
  ExternalLoginLinked: 'Proveedor vinculado',
  ExternalLoginUnlinked: 'Proveedor desvinculado',
  RegistrationSucceeded: 'Registro exitoso',
  RegistrationFailed: 'Registro fallido',
  EmailConfirmed: 'Correo confirmado',
  EmailConfirmationFailed: 'Confirmacion de correo fallida',
}

const fieldLabels: Record<string, string> = {
  email: 'Correo',
  isActive: 'Estado',
  emailConfirmed: 'Correo confirmado',
  firstName: 'Nombre',
  lastName1: 'Primer apellido',
  lastName2: 'Segundo apellido',
  identification: 'Identificacion',
  roles: 'Roles',
  description: 'Descripcion',
  permissionCodes: 'Permisos',
  wasSuccessful: 'Resultado',
  failureReason: 'Detalle',
  riskScore: 'Riesgo',
}

export function getAuditActionLabel(action: string) {
  return actionLabels[action] ?? action
}

export function getAuditFieldLabel(field: string) {
  return fieldLabels[field] ?? field
}

export function parseAuditValues(value: string | null) {
  if (!value) {
    return null
  }

  try {
    return JSON.parse(value) as Record<string, unknown>
  } catch {
    return null
  }
}

export function formatAuditValue(value: unknown) {
  if (value === null || value === undefined || value === '') {
    return 'Sin valor'
  }

  if (typeof value === 'boolean') {
    return value ? 'Si' : 'No'
  }

  if (Array.isArray(value)) {
    return value.length > 0 ? value.join(', ') : 'Ninguno'
  }

  return String(value)
}

export function getAuditChanges(
  oldValuesJson: string | null,
  newValuesJson: string | null,
) {
  const before = parseAuditValues(oldValuesJson) ?? {}
  const after = parseAuditValues(newValuesJson) ?? {}
  const keys = Array.from(new Set([...Object.keys(before), ...Object.keys(after)]))

  return keys
    .filter((key) => JSON.stringify(before[key]) !== JSON.stringify(after[key]))
    .map((key) => ({
      field: key,
      before: before[key],
      after: after[key],
    }))
}
