type ExternalCallbackDestinationOptions = {
  provider: string
  flow: string | null
  intent: string | null
  created: string | null
}

export function resolveExternalCallbackDestination({
  provider,
  flow,
  intent,
  created,
}: ExternalCallbackDestinationOptions) {
  const encodedProvider = encodeURIComponent(provider)

  if (flow === 'link') {
    return `/seguridad/proveedores?status=linked&provider=${encodedProvider}`
  }

  if (flow === 'login' && created === 'true') {
    return `/registro/completar-perfil?provider=${encodedProvider}`
  }

  if (intent === 'register') {
    return `/seguridad?status=existing-account&provider=${encodedProvider}`
  }

  return `/seguridad?status=login&provider=${encodedProvider}`
}
