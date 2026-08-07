export const providers = [
  {
    scheme: 'Google',
    displayName: 'Continuar con Google',
    enabled: true,
  },
  {
    scheme: 'Facebook',
    displayName: 'Continuar con Facebook',
    enabled: true,
  },
]

export const currentUser = {
  userId: '4e7dca7b-5346-4e76-87a5-4d2bf18ea111',
  personId: '10b71746-d4e5-4ab0-bde7-28a69f520222',
  playerId: null,
  email: 'seguridad@isc.local',
  fullName: 'Andrea Solano',
  roles: ['admin_club'],
  permissions: [
    'players.view',
    'evaluations.view',
    'matches.view',
    'trainings.view',
    'reports.view',
  ],
  currentSessionId: 'a1d24b0d-2e8b-40b8-9ca2-15f0f5f63333',
  sessionExpiresAtUtc: '2026-07-31T00:00:00Z',
}

export const fanUser = {
  ...currentUser,
  email: 'aficionado@isc.local',
  fullName: 'Daniela Vargas',
  roles: ['fan'],
  permissions: [],
}

export const linkedProviders = [
  {
    scheme: 'Google',
    displayName: 'Continuar con Google',
  },
]

export const sessions = [
  {
    userSessionId: 'a1d24b0d-2e8b-40b8-9ca2-15f0f5f63333',
    deviceName: 'Chrome en Windows',
    ipAddressMasked: '190.10.x.x',
    riskLevel: 'Low',
    issuedAtUtc: '2026-07-30T15:00:00Z',
    lastActivityAtUtc: '2026-07-30T15:25:00Z',
    expiresAtUtc: '2026-07-31T00:00:00Z',
    revokedAtUtc: null,
    revocationReason: null,
    isCurrent: true,
  },
  {
    userSessionId: 'e3d6ef73-a402-4550-ae8d-5c9029ac4444',
    deviceName: 'Safari en iOS',
    ipAddressMasked: '190.10.x.x',
    riskLevel: 'Medium',
    issuedAtUtc: '2026-07-29T20:00:00Z',
    lastActivityAtUtc: '2026-07-30T14:05:00Z',
    expiresAtUtc: '2026-07-30T22:00:00Z',
    revokedAtUtc: null,
    revocationReason: null,
    isCurrent: false,
  },
]
