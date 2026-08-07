import { useDeferredValue, useEffect, useState } from 'react'
import { Pagination } from '@/design-system/components/Pagination'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  exportAuditEntries,
  fetchAuditEntries,
  getErrorMessage,
} from '@/features/administration/api/administrationApi'
import { AuditEntryCard } from '@/features/administration/components/AuditEntryCard'
import type { AuditPage, AuditQuery } from '@/shared/types/administration'

const auditActions = [
  ['CreateUser', 'Usuario creado'],
  ['UpdateUser', 'Usuario actualizado'],
  ['DeleteUser', 'Usuario eliminado'],
  ['CreateRole', 'Rol creado'],
  ['UpdateRole', 'Rol actualizado'],
  ['DeleteRole', 'Rol eliminado'],
  ['LoginSucceeded', 'Inicio de sesion exitoso'],
  ['LoginFailed', 'Inicio de sesion fallido'],
  ['Logout', 'Cierre de sesion'],
  ['SessionRevoked', 'Sesion revocada'],
  ['ExternalLoginSucceeded', 'Acceso externo exitoso'],
  ['ExternalLoginFailed', 'Acceso externo fallido'],
  ['RegistrationSucceeded', 'Registro exitoso'],
  ['EmailConfirmed', 'Correo confirmado'],
] as const

const initialQuery: AuditQuery = {
  search: '',
  action: '',
  source: 'all',
  dateFrom: '',
  dateTo: '',
  page: 1,
  pageSize: 25,
}

type AuditWorkspaceProps = {
  canExport: boolean
}

export function AuditWorkspace({ canExport }: AuditWorkspaceProps) {
  const [query, setQuery] = useState<AuditQuery>(initialQuery)
  const deferredSearch = useDeferredValue(query.search)
  const [data, setData] = useState<AuditPage | null>(null)
  const [loading, setLoading] = useState(true)
  const [exporting, setExporting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  useEffect(() => {
    let active = true

    async function loadAudit() {
      try {
        setLoading(true)
        const result = await fetchAuditEntries({
          search: deferredSearch,
          action: query.action,
          source: query.source,
          dateFrom: query.dateFrom,
          dateTo: query.dateTo,
          page: query.page,
          pageSize: query.pageSize,
        })

        if (active) {
          setData(result)
          setErrorMessage(null)
        }
      } catch (error) {
        if (active) {
          setErrorMessage(
            error instanceof Error
              ? error.message
              : 'No fue posible cargar la auditoria.',
          )
        }
      } finally {
        if (active) {
          setLoading(false)
        }
      }
    }

    void loadAudit()

    return () => {
      active = false
    }
  }, [
    deferredSearch,
    query.action,
    query.dateFrom,
    query.dateTo,
    query.page,
    query.pageSize,
    query.source,
  ])

  async function handleExport() {
    try {
      setExporting(true)
      setErrorMessage(null)
      const result = await exportAuditEntries(query)
      const url = URL.createObjectURL(result.blob)
      const link = document.createElement('a')
      link.href = url
      link.download = result.fileName ?? 'auditoria-isc.csv'
      document.body.append(link)
      link.click()
      link.remove()
      URL.revokeObjectURL(url)
    } catch (error) {
      setErrorMessage(
        getErrorMessage(error, 'No fue posible exportar la auditoria.'),
      )
    } finally {
      setExporting(false)
    }
  }

  return (
    <section className="ops-workspace" aria-labelledby="audit-workspace-title">
      <div className="ops-workspace__heading">
        <div>
          <p className="section-kicker">Auditoria</p>
          <h2 id="audit-workspace-title">Trazabilidad administrativa</h2>
          <p>Revisa accesos, cambios, responsables y correlacion en una sola linea de tiempo.</p>
        </div>
        {canExport ? (
          <Button
            variant="secondary"
            disabled={exporting}
            onClick={() => void handleExport()}
          >
            {exporting ? 'Exportando...' : 'Exportar CSV'}
          </Button>
        ) : null}
      </div>

      <SolidSurface className="ops-filter-bar ops-filter-bar--audit">
        <div className="ops-search-field">
          <label htmlFor="audit-search">Buscar evento</label>
          <input
            id="audit-search"
            type="search"
            className="text-input"
            value={query.search}
            onChange={(event) =>
              setQuery((current) => ({
                ...current,
                search: event.target.value,
                page: 1,
              }))
            }
            placeholder="Actor, accion, registro o correlacion"
          />
        </div>

        <div className="field">
          <label htmlFor="audit-source">Origen</label>
          <select
            id="audit-source"
            className="text-input"
            value={query.source}
            onChange={(event) =>
              setQuery((current) => ({
                ...current,
                source: event.target.value as AuditQuery['source'],
                action: '',
                page: 1,
              }))
            }
          >
            <option value="all">Todo el sistema</option>
            <option value="authentication">Accesos y seguridad</option>
            <option value="administration">Cambios administrativos</option>
          </select>
        </div>

        <div className="field">
          <label htmlFor="audit-action">Accion</label>
          <select
            id="audit-action"
            className="text-input"
            value={query.action}
            onChange={(event) =>
              setQuery((current) => ({
                ...current,
                action: event.target.value,
                page: 1,
              }))
            }
          >
            <option value="">Todas las acciones</option>
            {auditActions.map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </div>

        <div className="field">
          <label htmlFor="audit-date-from">Desde</label>
          <input
            id="audit-date-from"
            className="text-input"
            type="date"
            value={query.dateFrom}
            max={query.dateTo || undefined}
            onChange={(event) =>
              setQuery((current) => ({
                ...current,
                dateFrom: event.target.value,
                page: 1,
              }))
            }
          />
        </div>

        <div className="field">
          <label htmlFor="audit-date-to">Hasta</label>
          <input
            id="audit-date-to"
            className="text-input"
            type="date"
            value={query.dateTo}
            min={query.dateFrom || undefined}
            onChange={(event) =>
              setQuery((current) => ({
                ...current,
                dateTo: event.target.value,
                page: 1,
              }))
            }
          />
        </div>
      </SolidSurface>

      {errorMessage ? (
        <StatusMessage tone="error" message={errorMessage} />
      ) : null}

      <SolidSurface density="dense" className="ops-audit-surface">
        <div className="ops-results-bar">
          <p>
            <strong>{data?.totalCount ?? 0}</strong> eventos
          </p>
          {loading ? <span role="status">Actualizando...</span> : null}
        </div>

        {data && data.items.length > 0 ? (
          <div className="ops-audit-timeline ops-audit-timeline--page">
            {data.items.map((entry) => (
              <AuditEntryCard key={entry.entryId} entry={entry} />
            ))}
          </div>
        ) : loading ? (
          <div className="ops-table-loading" role="status">
            <div className="page-loading__spinner" aria-hidden="true" />
            <span>Cargando eventos...</span>
          </div>
        ) : (
          <div className="ops-empty-state">
            <strong>Sin eventos para estos filtros</strong>
            <p>Prueba otra accion o termino de busqueda.</p>
          </div>
        )}

        {data ? (
          <Pagination
            page={data.page}
            pageSize={data.pageSize}
            totalCount={data.totalCount}
            totalPages={data.totalPages}
            onPageChange={(page) =>
              setQuery((current) => ({ ...current, page }))
            }
            onPageSizeChange={(pageSize) =>
              setQuery((current) => ({ ...current, pageSize, page: 1 }))
            }
          />
        ) : null}
      </SolidSurface>
    </section>
  )
}
