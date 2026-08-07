import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { SectionHeader } from '@/design-system/components/SectionHeader'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  fetchLinkedProviders,
  fetchProviders,
  startProviderLink,
  unlinkProvider,
} from '@/features/authentication/api/authApi'
import { ProviderRow } from '@/features/authentication/components/ProviderRow'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import type {
  ExternalAuthenticationProvider,
  ExternalLogin,
} from '@/shared/types/auth'

export function LinkedProvidersPage() {
  usePageTitle('Inter San Carlos | Proveedores vinculados')

  const [searchParams] = useSearchParams()
  const [providers, setProviders] = useState<ExternalAuthenticationProvider[]>([])
  const [linkedProviders, setLinkedProviders] = useState<ExternalLogin[]>([])
  const [busyProvider, setBusyProvider] = useState<string | null>(null)
  const [feedback, setFeedback] = useState<string | null>(null)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  useEffect(() => {
    let active = true

    async function loadData() {
      try {
        const [availableProviders, currentLinked] = await Promise.all([
          fetchProviders(),
          fetchLinkedProviders(),
        ])

        if (!active) {
          return
        }

        setProviders(availableProviders)
        setLinkedProviders(currentLinked)
        setErrorMessage(null)
      } catch (error) {
        if (!active) {
          return
        }

        setErrorMessage(
          error instanceof Error
            ? error.message
            : 'No fue posible cargar los proveedores.',
        )
      }
    }

    void loadData()

    return () => {
      active = false
    }
  }, [])

  useEffect(() => {
    const status = searchParams.get('status')
    const provider = searchParams.get('provider')

    if (status === 'linked' && provider) {
      setFeedback(`${provider} vinculado correctamente.`)
    }
  }, [searchParams])

  async function handleLink(provider: ExternalAuthenticationProvider) {
    setBusyProvider(provider.scheme)

    try {
      await startProviderLink(provider.scheme)
    } catch (error) {
      setErrorMessage(
        error instanceof Error
          ? error.message
          : 'No fue posible iniciar la vinculacion.',
      )
      setBusyProvider(null)
    }
  }

  async function handleUnlink(provider: ExternalAuthenticationProvider) {
    try {
      setBusyProvider(provider.scheme)
      await unlinkProvider(provider.scheme)

      const currentLinked = await fetchLinkedProviders()
      setLinkedProviders(currentLinked)
      setFeedback(`${provider.displayName} desvinculado correctamente.`)
      setErrorMessage(null)
    } catch (error) {
      setErrorMessage(
        error instanceof Error
          ? error.message
          : 'No fue posible desvincular el proveedor.',
      )
    } finally {
      setBusyProvider(null)
    }
  }

  return (
    <div className="page-stack">
      <SectionHeader
        kicker="Seguridad"
        title="Proveedores vinculados"
        subtitle="Agrega o retira proveedores externos sin exponer datos tecnicos como contenido principal."
      />

      {feedback ? <StatusMessage tone="success" message={feedback} /> : null}
      {errorMessage ? (
        <StatusMessage tone="error" message={errorMessage} />
      ) : null}

      <SolidSurface
        as="section"
        density="dense"
        className="surface-block surface-block--dense"
      >
        {providers.map((provider) => {
          const linkedLogin = linkedProviders.find(
            (item) => item.scheme === provider.scheme,
          )

          return (
            <ProviderRow
              key={provider.scheme}
              provider={provider}
              linkedLogin={linkedLogin}
              loading={busyProvider === provider.scheme}
              onLink={handleLink}
              onUnlink={handleUnlink}
            />
          )
        })}
      </SolidSurface>
    </div>
  )
}
