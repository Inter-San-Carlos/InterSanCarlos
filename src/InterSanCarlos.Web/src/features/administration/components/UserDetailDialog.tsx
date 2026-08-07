import {
  useEffect,
  useState,
  type Dispatch,
  type FormEvent,
  type SetStateAction,
} from 'react'
import { GlassModal } from '@/design-system/components/GlassModal'
import { Pagination } from '@/design-system/components/Pagination'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import { fetchAuditEntries } from '@/features/administration/api/administrationApi'
import { AuditEntryCard } from '@/features/administration/components/AuditEntryCard'
import {
  UserAccessFields,
  UserDataFields,
} from '@/features/administration/components/UserFormSections'
import {
  buildUserEditorState,
  type UserEditorState,
} from '@/features/administration/lib/administrationState'
import { formatDateTime } from '@/shared/lib/date'
import type {
  AdminRole,
  AdminUserDetail,
  AuditPage,
} from '@/shared/types/administration'

type DetailTab = 'profile' | 'access' | 'activity'

type UserDetailDialogProps = {
  open: boolean
  user: AdminUserDetail | null
  editor: UserEditorState | null
  setEditor: Dispatch<SetStateAction<UserEditorState | null>>
  roles: AdminRole[]
  canUpdate: boolean
  canDelete: boolean
  canViewRoles: boolean
  canViewAudit: boolean
  saveBusy: boolean
  deleteBusy: boolean
  errorMessage: string | null
  onSave: (event: FormEvent<HTMLFormElement>) => void
  onDelete: () => void
  onClose: () => void
}

export function UserDetailDialog({
  open,
  user,
  editor,
  setEditor,
  roles,
  canUpdate,
  canDelete,
  canViewRoles,
  canViewAudit,
  saveBusy,
  deleteBusy,
  errorMessage,
  onSave,
  onDelete,
  onClose,
}: UserDetailDialogProps) {
  const [tab, setTab] = useState<DetailTab>('profile')
  const [auditPage, setAuditPage] = useState<AuditPage | null>(null)
  const [auditLoading, setAuditLoading] = useState(false)
  const [auditError, setAuditError] = useState<string | null>(null)
  const [auditPageNumber, setAuditPageNumber] = useState(1)

  const isDirty = Boolean(
    user &&
      editor &&
      JSON.stringify(editor) !== JSON.stringify(buildUserEditorState(user)),
  )

  useEffect(() => {
    if (!open) {
      setTab('profile')
      setAuditPageNumber(1)
      setAuditPage(null)
      setAuditError(null)
    }
  }, [open, user?.userId])

  useEffect(() => {
    if (!open || tab !== 'activity' || !canViewAudit || !user) {
      return
    }

    let active = true
    const userId = user.userId

    async function loadAudit() {
      try {
        setAuditLoading(true)
        const result = await fetchAuditEntries({
          search: '',
          action: '',
          recordId: userId,
          source: 'all',
          dateFrom: '',
          dateTo: '',
          page: auditPageNumber,
          pageSize: 10,
        })

        if (active) {
          setAuditPage(result)
          setAuditError(null)
        }
      } catch (error) {
        if (active) {
          setAuditError(
            error instanceof Error
              ? error.message
              : 'No fue posible cargar la actividad.',
          )
        }
      } finally {
        if (active) {
          setAuditLoading(false)
        }
      }
    }

    void loadAudit()

    return () => {
      active = false
    }
  }, [auditPageNumber, canViewAudit, open, tab, user])

  function requestClose() {
    if (
      isDirty &&
      !window.confirm('Hay cambios sin guardar. ¿Deseas cerrar el perfil?')
    ) {
      return
    }

    onClose()
  }

  if (!user || !editor) {
    return null
  }

  return (
    <GlassModal
      open={open}
      onClose={requestClose}
      title={user.fullName}
      className="ops-user-dialog"
      size="wide"
    >
      <form className="ops-dialog-layout" onSubmit={onSave}>
        <div className="ops-user-context">
          <div className="ops-user-context__identity">
            <span className="ops-user-avatar" aria-hidden="true">
              {user.fullName
                .split(' ')
                .slice(0, 2)
                .map((part) => part[0])
                .join('')}
            </span>
            <div>
              <strong>{user.email}</strong>
              <span>
                {user.isDeleted
                  ? 'Cuenta eliminada'
                  : user.isActive
                    ? 'Cuenta activa'
                    : 'Cuenta inactiva'}{' '}
                ·{' '}
                {user.activeSessionCount} sesiones
              </span>
            </div>
          </div>

          <dl className="ops-user-milestones">
            <div>
              <dt>Creado</dt>
              <dd>{formatDateTime(user.createdAtUtc)}</dd>
            </div>
            <div>
              <dt>Ultimo acceso</dt>
              <dd>{formatDateTime(user.lastLoginAtUtc)}</dd>
            </div>
            <div>
              <dt>Ultimo cambio</dt>
              <dd>{formatDateTime(user.updatedAtUtc)}</dd>
            </div>
          </dl>
        </div>

        <div className="ops-detail-tabs" role="tablist" aria-label="Detalle">
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'profile'}
            onClick={() => setTab('profile')}
          >
            Datos
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'access'}
            onClick={() => setTab('access')}
          >
            Acceso
          </button>
          {canViewAudit ? (
            <button
              type="button"
              role="tab"
              aria-selected={tab === 'activity'}
              onClick={() => setTab('activity')}
            >
              Actividad
            </button>
          ) : null}
        </div>

        <div className="ops-dialog-scroll">
          {errorMessage ? (
            <StatusMessage tone="error" message={errorMessage} />
          ) : null}

          {tab === 'profile' ? (
            <UserDataFields
              idPrefix="edit-user"
              state={editor}
              setState={setEditor as Dispatch<SetStateAction<UserEditorState>>}
              disabled={!canUpdate || user.isDeleted}
            />
          ) : null}

          {tab === 'access' ? (
            <UserAccessFields
              state={editor}
              setState={setEditor as Dispatch<SetStateAction<UserEditorState>>}
              roles={canViewRoles ? roles : []}
              disabled={!canUpdate || user.isDeleted}
            />
          ) : null}

          {tab === 'access' && canDelete && !user.isDeleted ? (
            <section className="ops-danger-zone" aria-labelledby="delete-user-title">
              <div>
                <h3 id="delete-user-title">Eliminar usuario</h3>
                <p>
                  Revoca sus sesiones, retira sus roles y conserva la
                  trazabilidad histórica.
                </p>
              </div>
              <Button
                variant="danger"
                disabled={deleteBusy}
                onClick={() => {
                  if (
                    window.confirm(
                      `¿Eliminar a ${user.fullName}? Esta acción no se puede deshacer.`,
                    )
                  ) {
                    onDelete()
                  }
                }}
              >
                {deleteBusy ? 'Eliminando...' : 'Eliminar usuario'}
              </Button>
            </section>
          ) : null}

          {tab === 'activity' ? (
            <SolidSurface className="ops-user-activity">
              {auditLoading ? (
                <div className="inline-loading" role="status">
                  <div className="page-loading__spinner" aria-hidden="true" />
                  <span>Cargando actividad...</span>
                </div>
              ) : auditError ? (
                <StatusMessage tone="error" message={auditError} />
              ) : auditPage && auditPage.items.length > 0 ? (
                <>
                  <div className="ops-audit-timeline">
                    {auditPage.items.map((entry) => (
                      <AuditEntryCard key={entry.entryId} entry={entry} />
                    ))}
                  </div>
                  <Pagination
                    page={auditPage.page}
                    pageSize={auditPage.pageSize}
                    totalCount={auditPage.totalCount}
                    totalPages={auditPage.totalPages}
                    onPageChange={setAuditPageNumber}
                  />
                </>
              ) : (
                <div className="ops-empty-state">
                  <strong>Sin cambios administrativos</strong>
                  <p>No hay eventos vinculados a esta cuenta.</p>
                </div>
              )}
            </SolidSurface>
          ) : null}
        </div>

        <div className="ops-dialog-actions">
          <span>{isDirty ? 'Cambios sin guardar' : 'Sin cambios pendientes'}</span>
          <div>
            <Button variant="secondary" onClick={requestClose}>
              Cerrar
            </Button>
            {canUpdate && !user.isDeleted && tab !== 'activity' ? (
              <Button type="submit" disabled={saveBusy || !isDirty}>
                {saveBusy ? 'Guardando...' : 'Guardar cambios'}
              </Button>
            ) : null}
          </div>
        </div>
      </form>
    </GlassModal>
  )
}
