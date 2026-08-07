import {
  getErrorMessage,
  requestJson,
  requestVoid,
} from '@/shared/api/http'
import { getDeviceFingerprint } from '@/shared/lib/deviceFingerprint'
import type {
  CsrfTokenResponse,
  CurrentUser,
  ExternalAuthenticationProvider,
  ExternalLogin,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  MfaStatus,
  AuthenticatorSetup,
  RecoveryCodes,
  RegisterRequest,
  RegistrationResponse,
  ResetPasswordRequest,
  RevokedSessionsResponse,
  UserSession,
  VerifyMfaChallengeRequest,
} from '@/shared/types/auth'

function encodeProvider(provider: string) {
  return encodeURIComponent(provider)
}

export type ExternalAuthenticationIntent = 'login' | 'register'

type ExternalLoginOptions = {
  rememberMe?: boolean
  deviceName?: string
  intent?: ExternalAuthenticationIntent
}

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

export async function fetchCurrentUser() {
  return requestJson<CurrentUser>('/api/auth/me')
}

export async function loginWithPassword(request: LoginRequest) {
  const init = await withCsrf(
    {
      method: 'POST',
      headers: {
        'X-Device-Fingerprint': getDeviceFingerprint(),
      },
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<LoginResponse>('/api/auth/login', init)
}

export async function verifyMfaChallenge(
  request: VerifyMfaChallengeRequest,
) {
  const init = await withCsrf(
    {
      method: 'POST',
      headers: {
        'X-Device-Fingerprint': getDeviceFingerprint(),
      },
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<LoginResponse>('/api/auth/mfa/challenge/verify', init)
}

export async function fetchMfaStatus() {
  return requestJson<MfaStatus>('/api/auth/mfa/status')
}

export async function beginAuthenticatorSetup() {
  const init = await withCsrf({ method: 'POST', body: '{}' }, 'application/json')

  return requestJson<AuthenticatorSetup>(
    '/api/auth/mfa/authenticator/setup',
    init,
  )
}

export async function enableAuthenticator(code: string) {
  const init = await withCsrf(
    { method: 'POST', body: JSON.stringify({ code }) },
    'application/json',
  )

  return requestJson<RecoveryCodes>(
    '/api/auth/mfa/authenticator/enable',
    init,
  )
}

export async function regenerateRecoveryCodes() {
  const init = await withCsrf({ method: 'POST', body: '{}' }, 'application/json')

  return requestJson<RecoveryCodes>(
    '/api/auth/mfa/recovery-codes/regenerate',
    init,
  )
}

export async function registerLocalAccount(request: RegisterRequest) {
  const init = await withCsrf(
    {
      method: 'POST',
      headers: {
        'X-Device-Fingerprint': getDeviceFingerprint(),
      },
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<RegistrationResponse>('/api/auth/register', init)
}

export async function requestPasswordReset(request: ForgotPasswordRequest) {
  const init = await withCsrf(
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestJson<{ message: string }>('/api/auth/forgot-password', init)
}

export async function resetPassword(request: ResetPasswordRequest) {
  const init = await withCsrf(
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
    'application/json',
  )

  return requestVoid('/api/auth/reset-password', init)
}

export async function fetchProviders() {
  return requestJson<ExternalAuthenticationProvider[]>(
    '/api/auth/external/providers',
  )
}

export async function fetchLinkedProviders() {
  return requestJson<ExternalLogin[]>('/api/auth/external/logins')
}

export async function fetchSessions() {
  return requestJson<UserSession[]>('/api/auth/sessions')
}

export function buildExternalLoginUrl(
  provider: string,
  options: ExternalLoginOptions = {},
  origin = window.location.origin,
) {
  const url = new URL(
    `/api/auth/external/${encodeProvider(provider)}/start`,
    origin,
  )

  url.searchParams.set(
    'rememberMe',
    options?.rememberMe ? 'true' : 'false',
  )
  url.searchParams.set('deviceName', options?.deviceName?.trim() ?? '')
  url.searchParams.set('deviceFingerprint', getDeviceFingerprint())
  url.searchParams.set('intent', options.intent ?? 'login')

  return url
}

export function startExternalLogin(
  provider: string,
  options: ExternalLoginOptions = {},
) {
  const url = buildExternalLoginUrl(provider, options)

  window.location.assign(url.toString())
}

export async function startProviderLink(provider: string) {
  const csrf = await getCsrfToken()
  const form = document.createElement('form')
  const tokenInput = document.createElement('input')

  form.method = 'post'
  form.action = `/api/auth/external/${encodeProvider(provider)}/link`
  form.hidden = true

  tokenInput.type = 'hidden'
  tokenInput.name = '__RequestVerificationToken'
  tokenInput.value = csrf.token

  form.append(tokenInput)
  document.body.append(form)
  form.submit()
  form.remove()
}

export async function unlinkProvider(provider: string) {
  const init = await withCsrf(
    {
      method: 'DELETE',
    },
  )

  return requestVoid(`/api/auth/external/${encodeProvider(provider)}/unlink`, init)
}

export async function logoutCurrentUser() {
  const init = await withCsrf(
    {
      method: 'POST',
      body: '{}',
    },
    'application/json',
  )

  return requestVoid('/api/auth/logout', init)
}

export async function revokeSession(sessionId: string) {
  const init = await withCsrf({
    method: 'DELETE',
  })

  return requestVoid(`/api/auth/sessions/${sessionId}`, init)
}

export async function revokeOtherSessions() {
  const init = await withCsrf({
    method: 'DELETE',
  })

  return requestJson<RevokedSessionsResponse>('/api/auth/sessions/others', init)
}

export { getErrorMessage }
