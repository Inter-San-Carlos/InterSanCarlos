export type CurrentUser = {
  userId: string
  personId: string
  playerId: string | null
  email: string
  fullName: string
  roles: string[]
  permissions: string[]
  currentSessionId: string
  sessionExpiresAtUtc: string
}

export type ExternalAuthenticationProvider = {
  scheme: string
  displayName: string
  enabled: boolean
}

export type ExternalLogin = {
  scheme: string
  displayName: string
}

export type UserSession = {
  userSessionId: string
  deviceName: string | null
  ipAddressMasked: string | null
  riskLevel: string
  issuedAtUtc: string
  lastActivityAtUtc: string
  expiresAtUtc: string
  revokedAtUtc: string | null
  revocationReason: string | null
  isCurrent: boolean
}

export type CsrfTokenResponse = {
  token: string
  headerName: string
}

export type LoginRequest = {
  email: string
  password: string
  rememberMe: boolean
  deviceName: string
}

export type LoginResponse = {
  user: CurrentUser | null
  mfaChallenge: MfaChallenge | null
  requiresMfa: boolean
}

export type MfaChallenge = {
  challengeToken: string
  expiresAtUtc: string
  maximumAttempts: number
  riskLevel: string
  allowedMethods: Array<'authenticator' | 'recovery'>
}

export type VerifyMfaChallengeRequest = {
  challengeToken: string
  code: string
  method: 'authenticator' | 'recovery'
}

export type MfaStatus = {
  twoFactorEnabled: boolean
  hasAuthenticator: boolean
  recoveryCodesRemaining: number
}

export type AuthenticatorSetup = {
  sharedKey: string
  authenticatorUri: string
}

export type RecoveryCodes = {
  recoveryCodes: string[]
}

export type RegisterRequest = {
  firstName: string
  lastName1: string
  lastName2: string | null
  identification: string
  birthDate: string
  email: string
  phone: string
  nationality: string
  address: string
  password: string
  confirmPassword: string
}

export type RegistrationResponse = {
  email: string
  requiresEmailConfirmation: boolean
}

export type ForgotPasswordRequest = {
  email: string
}

export type ResetPasswordRequest = {
  userId: string
  code: string
  password: string
  confirmPassword: string
}

export type RevokedSessionsResponse = {
  revokedSessions: number
}

export type ProblemDetails = {
  title?: string
  detail?: string
  status?: number
}
