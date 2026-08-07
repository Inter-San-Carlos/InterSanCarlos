export function getProviderDisplayName(provider?: string | null) {
  if (provider === 'Google') {
    return 'Google'
  }

  if (provider === 'Facebook') {
    return 'Facebook'
  }

  return provider || 'el proveedor'
}

export function getAuthErrorMessage(
  errorCode: string | null,
  providerName: string,
  flow: 'login' | 'link',
) {
  const prefix =
    flow === 'link'
      ? `No fue posible vincular ${providerName}.`
      : `No fue posible completar el acceso con ${providerName}.`

  switch (errorCode) {
    case 'ExistingEmailConflict':
      return 'Ya existe una cuenta con ese correo. Debes entrar con el metodo original y vincular el proveedor desde seguridad.'
    case 'EmailMissing':
      return 'El proveedor no entrego un correo electronico utilizable.'
    case 'UserInactive':
      return 'La cuenta existe, pero no esta disponible para acceder.'
    case 'ExternalIdentityUnavailable':
      return `${prefix} El proveedor no devolvio una identidad valida.`
    case 'AutoProvisioningDisabled':
      return 'El autorregistro externo no esta habilitado en este entorno.'
    case 'MfaRequired':
      return 'Esta cuenta debe entrar con correo, contrasena y segundo factor.'
    case 'ProviderNotEnabled':
      return 'El proveedor solicitado no esta habilitado.'
    case 'ProviderMismatch':
      return 'El proveedor devuelto no coincide con el flujo iniciado.'
    case 'UserProvisioningFailed':
      return 'No fue posible crear o completar la cuenta local.'
    case 'LinkConflict':
      return 'Ese proveedor ya esta vinculado a otra cuenta o ya existe en la cuenta actual.'
    case 'InvalidLinkState':
      return 'No fue posible validar el estado de la vinculacion.'
    default:
      return prefix
  }
}
