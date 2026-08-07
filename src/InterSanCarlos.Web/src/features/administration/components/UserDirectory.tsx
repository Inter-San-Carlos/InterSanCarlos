import type { Dispatch, SetStateAction } from 'react'
import { Pagination } from '@/design-system/components/Pagination'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import { formatDateTime } from '@/shared/lib/date'
import { getRoleLabel } from '@/shared/lib/permissions'
import type {
  AdminRole,
  AdminUserPage,
  AdminUserQuery,
} from '@/shared/types/administration'

type UserDirectoryProps = {
  data: AdminUserPage | null
  query: AdminUserQuery
  setQuery: Dispatch<SetStateAction<AdminUserQuery>>
  roles: AdminRole[]
  loading: boolean
  canCreate: boolean
  onCreate: () => void
  onSelectUser: (userId: string) => void
}

export function UserDirectory({
  data,
  query,
  setQuery,
  roles,
  loading,
  canCreate,
  onCreate,
  onSelectUser,
}: UserDirectoryProps) {
  const hasFilters = Boolean(
    query.search || query.status !== 'all' || query.role,
  )

  function updateQuery(patch: Partial<AdminUserQuery>) {
    setQuery((current) => ({ ...current, ...patch, page: 1 }))
  }

  return (
    <section className="ops-workspace" aria-labelledby="user-directory-title">
      <div className="ops-workspace__heading">
        <div>
          <p className="section-kicker">Usuarios</p>
          <h2 id="user-directory-title">Directorio de acceso</h2>
          <p>Encuentra una cuenta y revisa su estado antes de modificarla.</p>
        </div>
        {canCreate ? <Button onClick={onCreate}>Nuevo usuario</Button> : null}
      </div>

      <SolidSurface className="ops-filter-bar">
        <div className="ops-search-field">
          <label htmlFor="admin-user-search">Buscar</label>
          <input
            id="admin-user-search"
            type="search"
            className="text-input"
            placeholder="Nombre, correo o identificacion"
            value={query.search}
            onChange={(event) => updateQuery({ search: event.target.value })}
          />
        </div>

        <div className="field">
          <label htmlFor="admin-user-status">Estado</label>
          <select
            id="admin-user-status"
            className="text-input"
            value={query.status}
            onChange={(event) =>
              updateQuery({ status: event.target.value as AdminUserQuery['status'] })
            }
          >
            <option value="all">Todos</option>
            <option value="active">Activos</option>
            <option value="inactive">Inactivos</option>
            <option value="pending_email">Correo pendiente</option>
            <option value="no_login">Sin primer acceso</option>
            <option value="deleted">Eliminados</option>
          </select>
        </div>

        <div className="field">
          <label htmlFor="admin-user-role">Rol</label>
          <select
            id="admin-user-role"
            className="text-input"
            value={query.role}
            onChange={(event) => updateQuery({ role: event.target.value })}
          >
            <option value="">Todos los roles</option>
            {roles.map((role) => (
              <option key={role.roleId} value={role.name}>
                {getRoleLabel(role.name)}
              </option>
            ))}
          </select>
        </div>

        <div className="field">
          <label htmlFor="admin-user-sort">Ordenar</label>
          <select
            id="admin-user-sort"
            className="text-input"
            value={`${query.sort}:${query.direction}`}
            onChange={(event) => {
              const [sort, direction] = event.target.value.split(':')
              updateQuery({
                sort: sort as AdminUserQuery['sort'],
                direction: direction as AdminUserQuery['direction'],
              })
            }}
          >
            <option value="name:asc">Nombre A-Z</option>
            <option value="created:desc">Registro reciente</option>
            <option value="last_login:desc">Actividad reciente</option>
            <option value="email:asc">Correo A-Z</option>
          </select>
        </div>

        {hasFilters ? (
          <button
            type="button"
            className="ops-clear-filters"
            onClick={() =>
              setQuery((current) => ({
                ...current,
                search: '',
                status: 'all',
                role: '',
                page: 1,
              }))
            }
          >
            Limpiar filtros
          </button>
        ) : null}
      </SolidSurface>

      <SolidSurface density="dense" className="ops-data-surface">
        <div className="ops-results-bar">
          <p>
            <strong>{data?.totalCount ?? 0}</strong>{' '}
            {data?.totalCount === 1 ? 'usuario' : 'usuarios'}
          </p>
          {loading ? <span role="status">Actualizando...</span> : null}
        </div>

        {data && data.items.length > 0 ? (
          <div className="ops-table-scroll">
            <table className="ops-table ops-users-table">
              <thead>
                <tr>
                  <th scope="col">Persona</th>
                  <th scope="col">Acceso</th>
                  <th scope="col">Roles</th>
                  <th scope="col">Ultima actividad</th>
                  <th scope="col">Sesiones</th>
                  <th scope="col">
                    <span className="visually-hidden">Acciones</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((adminUser) => (
                  <tr key={adminUser.userId}>
                    <td data-label="Persona">
                      <button
                        type="button"
                        className="ops-person-button"
                        onClick={() => onSelectUser(adminUser.userId)}
                      >
                        <span className="ops-user-avatar" aria-hidden="true">
                          {adminUser.fullName
                            .split(' ')
                            .slice(0, 2)
                            .map((part) => part[0])
                            .join('')}
                        </span>
                        <span>
                          <strong>{adminUser.fullName}</strong>
                          <small>{adminUser.email}</small>
                        </span>
                      </button>
                    </td>
                    <td data-label="Acceso">
                      <div className="ops-status-stack">
                        <span
                          className={
                            adminUser.isActive
                              ? 'status-chip is-success'
                              : 'status-chip is-danger'
                          }
                        >
                          {adminUser.isDeleted
                            ? 'Eliminado'
                            : adminUser.isActive
                              ? 'Activo'
                              : 'Inactivo'}
                        </span>
                        {!adminUser.emailConfirmed ? (
                          <span className="status-chip is-warning">
                            Correo pendiente
                          </span>
                        ) : null}
                      </div>
                    </td>
                    <td data-label="Roles">
                      <div className="ops-role-summary">
                        {adminUser.roles.slice(0, 2).map((role) => (
                          <span key={role}>{getRoleLabel(role)}</span>
                        ))}
                        {adminUser.roles.length > 2 ? (
                          <small>+{adminUser.roles.length - 2}</small>
                        ) : null}
                      </div>
                    </td>
                    <td data-label="Ultima actividad">
                      <span className="ops-table-date">
                        {adminUser.lastLoginAtUtc
                          ? formatDateTime(adminUser.lastLoginAtUtc)
                          : 'Sin primer acceso'}
                      </span>
                    </td>
                    <td data-label="Sesiones">
                      <strong>{adminUser.activeSessionCount}</strong>
                    </td>
                    <td className="ops-table-action">
                      <Button
                        variant="secondary"
                        onClick={() => onSelectUser(adminUser.userId)}
                      >
                        Ver perfil
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : loading ? (
          <div className="ops-table-loading" role="status">
            <div className="page-loading__spinner" aria-hidden="true" />
            <span>Cargando usuarios...</span>
          </div>
        ) : (
          <div className="ops-empty-state">
            <strong>No encontramos usuarios</strong>
            <p>Ajusta los filtros o crea una cuenta nueva.</p>
          </div>
        )}

        {data ? (
          <Pagination
            page={data.page}
            pageSize={data.pageSize}
            totalCount={data.totalCount}
            totalPages={data.totalPages}
            onPageChange={(page) => setQuery((current) => ({ ...current, page }))}
            onPageSizeChange={(pageSize) =>
              setQuery((current) => ({ ...current, pageSize, page: 1 }))
            }
          />
        ) : null}
      </SolidSurface>
    </section>
  )
}
