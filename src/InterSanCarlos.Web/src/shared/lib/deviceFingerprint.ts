const storageKey = 'isc.web.deviceFingerprint'

export function getDeviceFingerprint() {
  const existing = window.localStorage.getItem(storageKey)

  if (existing) {
    return existing
  }

  const generated = window.crypto?.randomUUID
    ? window.crypto.randomUUID()
    : `isc-${Date.now()}-${Math.random().toString(16).slice(2, 10)}`

  window.localStorage.setItem(storageKey, generated)
  return generated
}

function detectBrowser() {
  const userAgent = window.navigator.userAgent

  if (userAgent.includes('Edg/')) {
    return 'Microsoft Edge'
  }

  if (userAgent.includes('Firefox/')) {
    return 'Firefox'
  }

  if (userAgent.includes('Chrome/')) {
    return 'Chrome'
  }

  if (userAgent.includes('Safari/')) {
    return 'Safari'
  }

  return 'Navegador'
}

function detectOperatingSystem() {
  const userAgent = window.navigator.userAgent

  if (userAgent.includes('Windows')) {
    return 'Windows'
  }

  if (userAgent.includes('Android')) {
    return 'Android'
  }

  if (userAgent.includes('iPhone') || userAgent.includes('iPad')) {
    return 'iOS'
  }

  if (userAgent.includes('Mac OS X')) {
    return 'macOS'
  }

  if (userAgent.includes('Linux')) {
    return 'Linux'
  }

  return 'tu equipo'
}

export function getDefaultDeviceName() {
  return `${detectBrowser()} en ${detectOperatingSystem()}`
}
