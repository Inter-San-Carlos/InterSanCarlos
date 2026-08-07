import {
  useEffect,
  useState,
  type Dispatch,
  type FormEvent,
  type SetStateAction,
} from 'react'
import { GlassModal } from '@/design-system/components/GlassModal'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  createAdminRole,
  deleteAdminRole,
  getErrorMessage,
  updateAdminRole,
} from '@/features/administration/api/administrationApi'
import { PermissionMatrix } from '@/features/administration/components/PermissionMatrix'
import {
  buildCreateRoleRequest,
  buildRoleEditorState,
  buildUpdateRoleRequest,
  initialCreateRoleState,
  type CreateRoleState,
  type RoleEditorState,
} from '@/features/administration/lib/administrationState'
import { getRoleLabel } from '@/shared/lib/permissions'
import type { AdminRole, PermissionGroup } from '@/shared/types/administration'

type RoleWorkspaceProps = {
  roles: AdminRole[]
  permissionGroups: PermissionGroup[]
  loading: boolean
  canCreate: boolean
  canUpdate: boolean
  canDelete: boolean
  onReload: () => Promise<void>
}

export function RoleWorkspace({
  roles,
  permissionGroups,
  loading,
  canCreate,
  canUpdate,
  canDelete,
  onReload,
}: RoleWorkspaceProps) {
  const [selectedRoleId, setSelectedRoleId] = useState<string | null>(null)
  const [editor, setEditor] = useState<RoleEditorState | null>(null)
  const [createState, setCreateState] =
    useState<CreateRoleState>(initialCreateRoleState)
  const [createOpen, setCreateOpen] = useState(false)
  const [saveBusy, setSaveBusy] = useState(false)
  const [createBusy, setCreateBusy] = useState(false)
  const [deleteBusy, setDeleteBusy] = useState(false)
  const [feedback, setFeedback] = useState<string | null>(null)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [search, setSearch] = useState('')

  const selectedRole =
    roles.find((role) => role.roleId === selectedRoleId) ?? null
  const filteredRoles = roles.filter((role) =>
    [role.name, getRoleLabel(role.name), role.description ?? '']
      .join(' ')
      .toLowerCase()
      .includes(search.trim().toLowerCase()),
  )

  useEffect(() => {
    if (selectedRole) {
      setEditor(buildRoleEditorState(selectedRole))
    } else {
      setEditor(null)
    }
  }, [selectedRole])

  async function handleSave(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!selectedRole || !editor) {
      return
    }

    try {
      setSaveBusy(true)
      await updateAdminRole(
        selectedRole.roleId,
        buildUpdateRoleRequest(editor),
      )
      await onReload()
      setFeedback('Rol actualizado correctamente.')
      setErrorMessage(null)
    } catch (error) {
      setErrorMessage(getErrorMessage(error, 'No fue posible actualizar el rol.'))
    } finally {
      setSaveBusy(false)
    }
  }

  async function handleCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    try {
      setCreateBusy(true)
      const role = await createAdminRole(buildCreateRoleRequest(createState))
      await onReload()
      setSelectedRoleId(role.roleId)
      setCreateState(initialCreateRoleState)
      setCreateOpen(false)
      setFeedback('Rol creado correctamente.')
      setErrorMessage(null)
    } catch (error) {
      setErrorMessage(getErrorMessage(error, 'No fue posible crear el rol.'))
    } finally {
      setCreateBusy(false)
    }
  }

  function openRoleCopy(role: AdminRole) {
    setCreateState({
      name: `custom_${role.name}`,
      description: role.description ?? '',
      isActive: true,
      permissionCodes: [...role.permissionCodes],
    })
    setCreateOpen(true)
  }

  async function handleDeleteRole() {
    if (!selectedRole) {
      return
    }

    if (
      !window.confirm(
        `¿Eliminar el rol ${getRoleLabel(selectedRole.name)}? Esta acción no se puede deshacer.`,
      )
    ) {
      return
    }

    try {
      setDeleteBusy(true)
      await deleteAdminRole(selectedRole.roleId)
      setSelectedRoleId(null)
      await onReload()
      setFeedback('Rol eliminado correctamente.')
      setErrorMessage(null)
    } catch (error) {
      setErrorMessage(getErrorMessage(error, 'No fue posible eliminar el rol.'))
    } finally {
      setDeleteBusy(false)
    }
  }

  const roleDirty = Boolean(
    selectedRole &&
      editor &&
      JSON.stringify(editor) !==
        JSON.stringify(buildRoleEditorState(selectedRole)),
  )

  return (
    <section className="ops-workspace" aria-labelledby="role-workspace-title">
      <div className="ops-workspace__heading">
        <div>
          <p className="section-kicker">Roles y permisos</p>
          <h2 id="role-workspace-title">Modelos de acceso</h2>
          <p>Comprueba cuantas personas usan un rol antes de modificarlo.</p>
        </div>
        {canCreate ? (
          <Button onClick={() => setCreateOpen(true)}>Nuevo rol</Button>
        ) : null}
      </div>

      {feedback ? <StatusMessage tone="success" message={feedback} /> : null}
      {errorMessage ? (
        <StatusMessage tone="error" message={errorMessage} />
      ) : null}

      <div className="ops-role-workspace">
        <SolidSurface density="dense" className="ops-role-list">
          <div className="ops-role-list__search">
            <label htmlFor="role-search">Buscar rol</label>
            <input
              id="role-search"
              className="text-input"
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Nombre o descripcion"
            />
          </div>

          {loading ? (
            <div className="ops-table-loading" role="status">
              <div className="page-loading__spinner" aria-hidden="true" />
              <span>Cargando roles...</span>
            </div>
          ) : (
            <div className="ops-role-list__items">
              {filteredRoles.map((role) => (
                <button
                  type="button"
                  key={role.roleId}
                  className={role.roleId === selectedRoleId ? 'is-active' : undefined}
                  onClick={() => {
                    setSelectedRoleId(role.roleId)
                    setEditor(buildRoleEditorState(role))
                  }}
                >
                  <span>
                    <strong>{getRoleLabel(role.name)}</strong>
                    <small>{role.description ?? role.name}</small>
                  </span>
                  <span className="ops-role-list__meta">
                    {!role.isActive ? <em>Inactivo</em> : null}
                    <b>{role.assignedUserCount}</b> usuarios
                    <b>{role.permissionCodes.length}</b> permisos
                  </span>
                </button>
              ))}
            </div>
          )}
        </SolidSurface>

        <SolidSurface className="ops-role-editor">
          {selectedRole && editor ? (
            <form onSubmit={handleSave}>
              <div className="ops-role-editor__heading">
                <div>
                  <p className="section-kicker">
                    {selectedRole.isSystemRole ? 'Rol del sistema' : 'Rol personalizado'}
                  </p>
                  <h3>{getRoleLabel(selectedRole.name)}</h3>
                  <span>{selectedRole.name}</span>
                </div>
                <div className="ops-role-impact">
                  <strong>{selectedRole.assignedUserCount}</strong>
                  <span>personas afectadas</span>
                </div>
              </div>

              {selectedRole.isSystemRole ? (
                <div className="ops-system-role-note">
                  <div>
                    <strong>Rol base protegido</strong>
                    <span>
                      Se sincroniza al iniciar el sistema. Duplica este modelo
                      para crear una variante editable.
                    </span>
                  </div>
                  {canCreate ? (
                    <Button
                      variant="secondary"
                      onClick={() => openRoleCopy(selectedRole)}
                    >
                      Duplicar rol
                    </Button>
                  ) : null}
                </div>
              ) : null}

              <div className="field">
                <label htmlFor="role-description">Descripcion operativa</label>
                <textarea
                  id="role-description"
                  className="text-area"
                  value={editor.description}
                  rows={2}
                  onChange={(event) =>
                    setEditor((current) =>
                      current
                        ? { ...current, description: event.target.value }
                        : current,
                    )
                  }
                  disabled={!canUpdate || selectedRole.isSystemRole}
                />
              </div>

              <label className="ops-switch ops-switch--inline">
                <input
                  type="checkbox"
                  checked={editor.isActive}
                  onChange={(event) =>
                    setEditor((current) =>
                      current
                        ? { ...current, isActive: event.target.checked }
                        : current,
                    )
                  }
                  disabled={!canUpdate || selectedRole.isSystemRole}
                />
                <span>
                  <strong>Rol activo</strong>
                  <small>Disponible para nuevas asignaciones.</small>
                </span>
              </label>

              <PermissionMatrix
                key={selectedRole.roleId}
                groups={permissionGroups}
                state={editor}
                setState={setEditor as Dispatch<SetStateAction<RoleEditorState>>}
                disabled={!canUpdate || selectedRole.isSystemRole}
              />

              {canUpdate && !selectedRole.isSystemRole ? (
                <div className="ops-role-editor__actions">
                  <span>
                    {roleDirty ? 'Cambios sin guardar' : 'Sin cambios pendientes'}
                  </span>
                  <div>
                    {canDelete ? (
                      <Button
                        variant="danger"
                        disabled={
                          deleteBusy || selectedRole.assignedUserCount > 0
                        }
                        title={
                          selectedRole.assignedUserCount > 0
                            ? 'Retira las asignaciones antes de eliminar.'
                            : undefined
                        }
                        onClick={() => void handleDeleteRole()}
                      >
                        {deleteBusy ? 'Eliminando...' : 'Eliminar rol'}
                      </Button>
                    ) : null}
                    <Button type="submit" disabled={saveBusy || !roleDirty}>
                      {saveBusy ? 'Guardando...' : 'Guardar rol'}
                    </Button>
                  </div>
                </div>
              ) : null}
            </form>
          ) : (
            <div className="ops-empty-state ops-empty-state--centered">
              <strong>Selecciona un rol</strong>
              <p>Veras su alcance, uso y permisos en este espacio.</p>
            </div>
          )}
        </SolidSurface>
      </div>

      <GlassModal
        open={createOpen}
        onClose={() => {
          setCreateOpen(false)
          setCreateState(initialCreateRoleState)
        }}
        title="Crear rol personalizado"
        className="ops-role-dialog"
        size="wide"
      >
        <form className="ops-dialog-layout" onSubmit={handleCreate}>
          <div className="ops-dialog-scroll">
            {errorMessage ? (
              <StatusMessage tone="error" message={errorMessage} />
            ) : null}
            <div className="field">
              <label htmlFor="create-role-name">Nombre tecnico</label>
              <input
                id="create-role-name"
                data-autofocus
                className="text-input"
                value={createState.name}
                onChange={(event) =>
                  setCreateState((current) => ({
                    ...current,
                    name: event.target.value,
                  }))
                }
                placeholder="coordinador_escuela"
                required
              />
            </div>
            <div className="field">
              <label htmlFor="create-role-description">Descripcion</label>
              <textarea
                id="create-role-description"
                className="text-area"
                value={createState.description}
                rows={2}
                onChange={(event) =>
                  setCreateState((current) => ({
                    ...current,
                    description: event.target.value,
                  }))
                }
              />
            </div>
            <PermissionMatrix
              groups={permissionGroups}
              state={createState}
              setState={setCreateState}
            />
          </div>
          <div className="ops-dialog-actions">
            <span>{createState.permissionCodes.length} permisos seleccionados</span>
            <div>
              <Button
                variant="secondary"
                onClick={() => {
                  setCreateOpen(false)
                  setCreateState(initialCreateRoleState)
                }}
              >
                Cancelar
              </Button>
              <Button type="submit" disabled={createBusy}>
                {createBusy ? 'Creando...' : 'Crear rol'}
              </Button>
            </div>
          </div>
        </form>
      </GlassModal>
    </section>
  )
}
