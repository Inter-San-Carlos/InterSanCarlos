import {
  useEffect,
  useRef,
  useState,
  type Dispatch,
  type SetStateAction,
} from 'react'
import { formatModuleName, toggleItem } from '@/features/administration/lib/administrationState'
import type { PermissionGroup } from '@/shared/types/administration'

type PermissionMatrixProps<T extends { permissionCodes: string[] }> = {
  groups: PermissionGroup[]
  state: T
  setState: Dispatch<SetStateAction<T>>
  disabled?: boolean
}

export function PermissionMatrix<T extends { permissionCodes: string[] }>({
  groups,
  state,
  setState,
  disabled = false,
}: PermissionMatrixProps<T>) {
  const [expandedModules, setExpandedModules] = useState<Set<string>>(
    new Set(),
  )
  const initialized = useRef(false)

  useEffect(() => {
    if (initialized.current || groups.length === 0) {
      return
    }

    setExpandedModules(
      new Set(
        groups
          .filter((group) =>
            group.permissions.some((permission) =>
              state.permissionCodes.includes(permission.code),
            ),
          )
          .map((group) => group.module),
      ),
    )
    initialized.current = true
  }, [groups, state.permissionCodes])

  return (
    <div className="ops-permission-matrix">
      {groups.map((group) => {
        const groupCodes = group.permissions.map((permission) => permission.code)
        const allSelected = groupCodes.every((code) =>
          state.permissionCodes.includes(code),
        )
        const selectedCount = groupCodes.filter((code) =>
          state.permissionCodes.includes(code),
        ).length

        return (
          <details
            className="ops-permission-group"
            key={group.module}
            open={expandedModules.has(group.module)}
            onToggle={(event) => {
              const open = event.currentTarget.open
              setExpandedModules((current) => {
                const next = new Set(current)
                if (open) {
                  next.add(group.module)
                } else {
                  next.delete(group.module)
                }
                return next
              })
            }}
          >
            <summary className="ops-permission-group__summary">
              <div>
                <h4>{formatModuleName(group.module)}</h4>
                <span>
                  {selectedCount} de {group.permissions.length} asignados
                </span>
              </div>
              <span className="ops-permission-group__chevron" aria-hidden="true">
                +
              </span>
            </summary>

            <div className="ops-permission-group__heading">
              <span>Permisos del modulo</span>
              {!disabled ? (
                <button
                  type="button"
                  onClick={() =>
                    setState((current) => ({
                      ...current,
                      permissionCodes: allSelected
                        ? current.permissionCodes.filter(
                            (code) => !groupCodes.includes(code),
                          )
                        : Array.from(
                            new Set([...current.permissionCodes, ...groupCodes]),
                          ),
                    }))
                  }
                >
                  {allSelected ? 'Quitar grupo' : 'Asignar grupo'}
                </button>
              ) : null}
            </div>

            <div className="ops-permission-group__items">
              {group.permissions.map((permission) => (
                <label key={permission.permissionId}>
                  <input
                    type="checkbox"
                    checked={state.permissionCodes.includes(permission.code)}
                    onChange={() =>
                      setState((current) => ({
                        ...current,
                        permissionCodes: toggleItem(
                          current.permissionCodes,
                          permission.code,
                        ),
                      }))
                    }
                    disabled={disabled}
                  />
                  <span>
                    <strong>{permission.name}</strong>
                    <small>{permission.description ?? permission.code}</small>
                  </span>
                </label>
              ))}
            </div>
          </details>
        )
      })}
    </div>
  )
}
