import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { SessionRow } from '@/features/authentication/components/SessionRow'
import type { UserSession } from '@/shared/types/auth'

const baseSession: UserSession = {
  userSessionId: 'session-1',
  deviceName: 'Chrome en Windows',
  ipAddressMasked: '127.0.x.x',
  riskLevel: 'Medium',
  issuedAtUtc: '2026-07-30T15:00:00Z',
  lastActivityAtUtc: '2026-07-30T15:10:00Z',
  expiresAtUtc: '2026-07-30T23:00:00Z',
  revokedAtUtc: null,
  revocationReason: null,
  isCurrent: true,
}

describe('SessionRow', () => {
  it('renders current session label and action', () => {
    render(
      <SessionRow session={baseSession} onRevoke={vi.fn()} />,
    )

    expect(screen.getByText('Sesion actual')).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Cerrar aqui' }),
    ).toBeInTheDocument()
  })
})
