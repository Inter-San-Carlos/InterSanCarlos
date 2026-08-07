import {
  useDeferredValue,
  useEffect,
  useEffectEvent,
  useState,
  type FormEvent,
} from 'react'
import { useSearchParams } from 'react-router-dom'
import { SectionHeader } from '@/design-system/components/SectionHeader'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import {
  createAdminUser,
  deleteAdminUser,
  fetchAdminRoles,
  fetchAdminUser,
  fetchAdminUsers,
  fetchPermissionCatalog,
  getErrorMessage,
  updateAdminUser,
} from '@/features/administration/api/administrationApi'
import {
  AdministrationTabs,
  type AdministrationView,
} from '@/features/administration/components/AdministrationTabs'
import { AuditWorkspace } from '@/features/administration/components/AuditWorkspace'
import { CreateUserDialog } from '@/features/administration/components/CreateUserDialog'
import { RoleWorkspace } from '@/features/administration/components/RoleWorkspace'
import { UserDetailDialog } from '@/features/administration/components/UserDetailDialog'
import { UserDirectory } from '@/features/administration/components/UserDirectory'
import {
  buildCreateUserRequest,
  buildUpdateUserRequest,
  buildUserEditorState,
  initialCreateUserState,
  type CreateUserState,
  type UserEditorState,
} from '@/features/administration/lib/administrationState'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import type {
  AdminRole,
  AdminUserDetail,
  AdminUserPage,
  AdminUserQuery,
  PermissionGroup,
} from '@/shared/types/administration'

const initialUserQuery: AdminUserQuery = {
  search: '',
  status: 'all',
  role: '',
  sort: 'name',
  direction: 'asc',
  page: 1,
  pageSize: 25,
}

export function AdministrationPage() {
  usePageTitle('Inter San Carlos | Administracion')

  const { user } = useAuth()
  const [searchParams, setSearchParams] = useSearchParams()
  const permissions = user?.permissions ?? []
  const canViewUsers = permissions.includes('users.view')
  const canCreateUsers = permissions.includes('users.create')
  const canUpdateUsers = permissions.includes('users.update')
  const canDeleteUsers = permissions.includes('users.delete')
  const canViewRoles = permissions.includes('roles.view')
  const canCreateRoles =
    permissions.includes('roles.create') &&
    permissions.includes('permissions.assign')
  const canUpdateRoles =
    permissions.includes('roles.update') &&
    permissions.includes('permissions.assign')
  const canDeleteRoles = permissions.includes('roles.delete')
  const canViewPermissions = permissions.includes('permissions.view')
  const canViewAudit = permissions.includes('audit.view')
  const canExportAudit = permissions.includes('audit.export')

  const availableViews = [
    canViewUsers ? 'users' : null,
    canViewRoles ? 'roles' : null,
    canViewAudit ? 'audit' : null,
  ].filter((view): view is AdministrationView => view !== null)
  const requestedView = searchParams.get('view') as AdministrationView | null
  const activeView =
    requestedView && availableViews.includes(requestedView)
      ? requestedView
      : availableViews[0] ?? 'users'

  const [userQuery, setUserQuery] =
    useState<AdminUserQuery>(initialUserQuery)
  const deferredUserSearch = useDeferredValue(userQuery.search)
  const [userPage, setUserPage] = useState<AdminUserPage | null>(null)
  const [usersLoading, setUsersLoading] = useState(false)
  const [roles, setRoles] = useState<AdminRole[]>([])
  const [permissionGroups, setPermissionGroups] = useState<PermissionGroup[]>([])
  const [rolesLoading, setRolesLoading] = useState(false)
  const [selectedUser, setSelectedUser] = useState<AdminUserDetail | null>(null)
  const [userEditor, setUserEditor] = useState<UserEditorState | null>(null)
  const [userDetailOpen, setUserDetailOpen] = useState(false)
  const [userDetailLoading, setUserDetailLoading] = useState(false)
  const [createUserOpen, setCreateUserOpen] = useState(false)
  const [createUserState, setCreateUserState] =
    useState<CreateUserState>(initialCreateUserState)
  const [saveUserBusy, setSaveUserBusy] = useState(false)
  const [createUserBusy, setCreateUserBusy] = useState(false)
  const [deleteUserBusy, setDeleteUserBusy] = useState(false)
  const [pageError, setPageError] = useState<string | null>(null)
  const [userOperationError, setUserOperationError] = useState<string | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)

  async function loadUsers(query: AdminUserQuery) {
    try {
      setUsersLoading(true)
      const result = await fetchAdminUsers(query)
      setUserPage(result)
      setPageError(null)
    } catch (error) {
      setPageError(
        getErrorMessage(error, 'No fue posible cargar el directorio.'),
      )
    } finally {
      setUsersLoading(false)
    }
  }

  async function loadRoles(includePermissions = false) {
    if (!canViewRoles) {
      return
    }

    try {
      setRolesLoading(true)
      const [loadedRoles, loadedPermissions] = await Promise.all([
        fetchAdminRoles(),
        includePermissions && canViewPermissions
          ? fetchPermissionCatalog()
          : Promise.resolve(permissionGroups),
      ])
      setRoles(loadedRoles)
      setPermissionGroups(loadedPermissions)
      setPageError(null)
    } catch (error) {
      setPageError(
        getErrorMessage(error, 'No fue posible cargar roles y permisos.'),
      )
    } finally {
      setRolesLoading(false)
    }
  }

  const loadRolesEffect = useEffectEvent(loadRoles)

  useEffect(() => {
    if (canViewRoles && roles.length === 0) {
      void loadRolesEffect(activeView === 'roles')
    }
  }, [activeView, canViewRoles, roles.length])

  useEffect(() => {
    if (activeView === 'roles' && canViewPermissions && permissionGroups.length === 0) {
      void loadRolesEffect(true)
    }
  }, [activeView, canViewPermissions, permissionGroups.length])

  useEffect(() => {
    if (activeView !== 'users' || !canViewUsers) {
      return
    }

    void loadUsers({
      search: deferredUserSearch,
      status: userQuery.status,
      role: userQuery.role,
      sort: userQuery.sort,
      direction: userQuery.direction,
      page: userQuery.page,
      pageSize: userQuery.pageSize,
    })
  }, [
    activeView,
    canViewUsers,
    deferredUserSearch,
    userQuery.direction,
    userQuery.page,
    userQuery.pageSize,
    userQuery.role,
    userQuery.sort,
    userQuery.status,
  ])

  function changeView(view: AdministrationView) {
    setSuccessMessage(null)
    setPageError(null)
    setSearchParams({ view })
  }

  async function openUser(userId: string) {
    try {
      setUserDetailLoading(true)
      setUserOperationError(null)
      const detail = await fetchAdminUser(userId)
      setSelectedUser(detail)
      setUserEditor(buildUserEditorState(detail))
      setUserDetailOpen(true)
    } catch (error) {
      setPageError(
        getErrorMessage(error, 'No fue posible abrir el perfil del usuario.'),
      )
    } finally {
      setUserDetailLoading(false)
    }
  }

  async function handleSaveUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!selectedUser || !userEditor) {
      return
    }

    try {
      setSaveUserBusy(true)
      setUserOperationError(null)
      const updated = await updateAdminUser(
        selectedUser.userId,
        buildUpdateUserRequest(userEditor),
      )
      setSelectedUser(updated)
      setUserEditor(buildUserEditorState(updated))
      await loadUsers({ ...userQuery, search: deferredUserSearch })
      setSuccessMessage('Cambios del usuario guardados correctamente.')
    } catch (error) {
      setUserOperationError(
        getErrorMessage(error, 'No fue posible actualizar el usuario.'),
      )
    } finally {
      setSaveUserBusy(false)
    }
  }

  async function handleCreateUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    try {
      setCreateUserBusy(true)
      setUserOperationError(null)
      const created = await createAdminUser(
        buildCreateUserRequest(createUserState),
      )
      setCreateUserState(initialCreateUserState)
      setCreateUserOpen(false)
      setSelectedUser(created)
      setUserEditor(buildUserEditorState(created))
      setUserDetailOpen(true)
      await loadUsers({ ...userQuery, search: deferredUserSearch })
      setSuccessMessage('Usuario creado correctamente.')
    } catch (error) {
      setUserOperationError(
        getErrorMessage(error, 'No fue posible crear el usuario.'),
      )
    } finally {
      setCreateUserBusy(false)
    }
  }

  async function handleDeleteUser() {
    if (!selectedUser) {
      return
    }

    try {
      setDeleteUserBusy(true)
      setUserOperationError(null)
      await deleteAdminUser(selectedUser.userId)
      setUserDetailOpen(false)
      setSelectedUser(null)
      setUserEditor(null)
      await loadUsers({ ...userQuery, search: deferredUserSearch })
      setSuccessMessage('Usuario eliminado y sesiones revocadas.')
    } catch (error) {
      setUserOperationError(
        getErrorMessage(error, 'No fue posible eliminar el usuario.'),
      )
    } finally {
      setDeleteUserBusy(false)
    }
  }

  const tabs = [
    canViewUsers
      ? {
          id: 'users' as const,
          label: 'Usuarios',
          detail: 'Cuentas y acceso',
          count: userPage?.totalCount,
        }
      : null,
    canViewRoles
      ? {
          id: 'roles' as const,
          label: 'Roles',
          detail: 'Permisos y alcance',
          count: roles.length || undefined,
        }
      : null,
    canViewAudit
      ? {
          id: 'audit' as const,
          label: 'Auditoria',
          detail: 'Cambios y responsables',
        }
      : null,
  ].filter((tab): tab is NonNullable<typeof tab> => tab !== null)

  return (
    <div className="page-stack ops-administration">
      <SectionHeader
        kicker="Administracion"
        title="Control de acceso"
        subtitle="Busca personas, ajusta responsabilidades y sigue cada cambio desde un solo lugar."
      />

      <AdministrationTabs
        activeView={activeView}
        views={tabs}
        onChange={changeView}
      />

      {successMessage ? (
        <StatusMessage tone="success" message={successMessage} />
      ) : null}
      {pageError ? <StatusMessage tone="error" message={pageError} /> : null}
      {userDetailLoading ? (
        <div className="ops-inline-progress" role="status">
          <div className="page-loading__spinner" aria-hidden="true" />
          <span>Abriendo perfil...</span>
        </div>
      ) : null}

      {activeView === 'users' && canViewUsers ? (
        <UserDirectory
          data={userPage}
          query={userQuery}
          setQuery={setUserQuery}
          roles={roles}
          loading={usersLoading}
          canCreate={canCreateUsers}
          onCreate={() => {
            setUserOperationError(null)
            setCreateUserOpen(true)
          }}
          onSelectUser={(userId) => void openUser(userId)}
        />
      ) : null}

      {activeView === 'roles' && canViewRoles ? (
        <RoleWorkspace
          roles={roles}
          permissionGroups={permissionGroups}
          loading={rolesLoading}
          canCreate={canCreateRoles}
          canUpdate={canUpdateRoles}
          canDelete={canDeleteRoles}
          onReload={() => loadRoles(true)}
        />
      ) : null}

      {activeView === 'audit' && canViewAudit ? (
        <AuditWorkspace canExport={canExportAudit} />
      ) : null}

      <UserDetailDialog
        open={userDetailOpen}
        user={selectedUser}
        editor={userEditor}
        setEditor={setUserEditor}
        roles={roles}
        canUpdate={canUpdateUsers}
        canDelete={
          canDeleteUsers && selectedUser?.userId !== user?.userId
        }
        canViewRoles={canViewRoles}
        canViewAudit={canViewAudit}
        saveBusy={saveUserBusy}
        deleteBusy={deleteUserBusy}
        errorMessage={userOperationError}
        onSave={(event) => void handleSaveUser(event)}
        onDelete={() => void handleDeleteUser()}
        onClose={() => {
          setUserDetailOpen(false)
          setUserOperationError(null)
        }}
      />

      <CreateUserDialog
        open={createUserOpen}
        state={createUserState}
        setState={setCreateUserState}
        roles={roles}
        busy={createUserBusy}
        errorMessage={userOperationError}
        onSubmit={(event) => void handleCreateUser(event)}
        onClose={() => {
          setCreateUserOpen(false)
          setUserOperationError(null)
        }}
      />
    </div>
  )
}
