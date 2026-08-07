import type { Dispatch, SetStateAction } from 'react'
import type { AdminRole } from '@/shared/types/administration'
import { getRoleLabel } from '@/shared/lib/permissions'
import {
  toggleItem,
  type CreateUserState,
  type UserEditorState,
} from '@/features/administration/lib/administrationState'

type UserDataFieldsProps<T extends UserEditorState> = {
  idPrefix: string
  state: T
  setState: Dispatch<SetStateAction<T>>
  disabled?: boolean
  showPassword?: boolean
}

export function UserDataFields<T extends UserEditorState>({
  idPrefix,
  state,
  setState,
  disabled = false,
  showPassword = false,
}: UserDataFieldsProps<T>) {
  const createState = showPassword
    ? (state as unknown as CreateUserState)
    : null

  return (
    <div className="ops-form-section">
      <div className="ops-form-section__heading">
        <h3>Datos personales</h3>
        <p>Informacion utilizada para identificar y contactar a la persona.</p>
      </div>

      <div className="field-grid field-grid--two">
        <div className="field">
          <label htmlFor={`${idPrefix}-first-name`}>Nombre</label>
          <input
            id={`${idPrefix}-first-name`}
            data-autofocus
            className="text-input"
            value={state.firstName}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                firstName: event.target.value,
              }))
            }
            disabled={disabled}
            required
          />
        </div>

        <div className="field">
          <label htmlFor={`${idPrefix}-last-name-1`}>Primer apellido</label>
          <input
            id={`${idPrefix}-last-name-1`}
            className="text-input"
            value={state.lastName1}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                lastName1: event.target.value,
              }))
            }
            disabled={disabled}
            required
          />
        </div>
      </div>

      <div className="field-grid field-grid--two">
        <div className="field">
          <label htmlFor={`${idPrefix}-last-name-2`}>Segundo apellido</label>
          <input
            id={`${idPrefix}-last-name-2`}
            className="text-input"
            value={state.lastName2}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                lastName2: event.target.value,
              }))
            }
            disabled={disabled}
          />
        </div>

        <div className="field">
          <label htmlFor={`${idPrefix}-identification`}>Identificacion</label>
          <input
            id={`${idPrefix}-identification`}
            className="text-input"
            value={state.identification}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                identification: event.target.value,
              }))
            }
            disabled={disabled}
            required
          />
        </div>
      </div>

      <div className="field-grid field-grid--two">
        <div className="field">
          <label htmlFor={`${idPrefix}-birth-date`}>Fecha de nacimiento</label>
          <input
            id={`${idPrefix}-birth-date`}
            className="text-input"
            type="date"
            value={state.birthDate}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                birthDate: event.target.value,
              }))
            }
            disabled={disabled}
          />
        </div>

        <div className="field">
          <label htmlFor={`${idPrefix}-phone`}>Telefono</label>
          <input
            id={`${idPrefix}-phone`}
            className="text-input"
            type="tel"
            value={state.phone}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                phone: event.target.value,
              }))
            }
            disabled={disabled}
          />
        </div>
      </div>

      <div className="field-grid field-grid--two">
        <div className="field">
          <label htmlFor={`${idPrefix}-email`}>Correo electronico</label>
          <input
            id={`${idPrefix}-email`}
            className="text-input"
            type="email"
            value={state.email}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                email: event.target.value,
              }))
            }
            disabled={disabled}
            required
          />
        </div>

        <div className="field">
          <label htmlFor={`${idPrefix}-nationality`}>Nacionalidad</label>
          <input
            id={`${idPrefix}-nationality`}
            className="text-input"
            value={state.nationality}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                nationality: event.target.value,
              }))
            }
            disabled={disabled}
          />
        </div>
      </div>

      <div className="field">
        <label htmlFor={`${idPrefix}-address`}>Direccion</label>
        <textarea
          id={`${idPrefix}-address`}
          className="text-area"
          value={state.address}
          rows={3}
          onChange={(event) =>
            setState((current) => ({
              ...current,
              address: event.target.value,
            }))
          }
          disabled={disabled}
        />
      </div>

      {showPassword ? (
        <div className="field-grid field-grid--two">
          <div className="field">
            <label htmlFor={`${idPrefix}-password`}>Contrasena inicial</label>
            <input
              id={`${idPrefix}-password`}
              className="text-input"
              type="password"
              autoComplete="new-password"
              value={createState?.password ?? ''}
              onChange={(event) =>
                setState((current) => ({
                  ...current,
                  password: event.target.value,
                }))
              }
              minLength={12}
              required
            />
          </div>

          <div className="field">
            <label htmlFor={`${idPrefix}-confirm-password`}>
              Confirmar contrasena
            </label>
            <input
              id={`${idPrefix}-confirm-password`}
              className="text-input"
              type="password"
              autoComplete="new-password"
              value={createState?.confirmPassword ?? ''}
              onChange={(event) =>
                setState((current) => ({
                  ...current,
                  confirmPassword: event.target.value,
                }))
              }
              minLength={12}
              required
            />
          </div>
        </div>
      ) : null}
    </div>
  )
}

type UserAccessFieldsProps<T extends UserEditorState> = {
  state: T
  setState: Dispatch<SetStateAction<T>>
  roles: AdminRole[]
  disabled?: boolean
}

export function UserAccessFields<T extends UserEditorState>({
  state,
  setState,
  roles,
  disabled = false,
}: UserAccessFieldsProps<T>) {
  return (
    <div className="ops-form-section">
      <div className="ops-form-section__heading">
        <h3>Acceso y roles</h3>
        <p>Define el estado de la cuenta y el alcance de sus acciones.</p>
      </div>

      <div className="ops-access-toggles">
        <label className="ops-switch">
          <input
            type="checkbox"
            checked={state.isActive}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                isActive: event.target.checked,
              }))
            }
            disabled={disabled}
          />
          <span>
            <strong>Cuenta activa</strong>
            <small>Puede iniciar sesion si cumple las demas validaciones.</small>
          </span>
        </label>

        <label className="ops-switch">
          <input
            type="checkbox"
            checked={state.emailConfirmed}
            onChange={(event) =>
              setState((current) => ({
                ...current,
                emailConfirmed: event.target.checked,
              }))
            }
            disabled={disabled}
          />
          <span>
            <strong>Correo confirmado</strong>
            <small>
              Si queda pendiente, la persona debe usar el enlace enviado.
            </small>
          </span>
        </label>
      </div>

      <fieldset className="ops-role-selector" disabled={disabled}>
        <legend>Roles asignados</legend>
        <div className="ops-role-selector__grid">
          {roles.filter((role) => role.isActive).map((role) => (
            <label key={role.roleId} className="ops-role-option">
              <input
                type="checkbox"
                checked={state.roles.includes(role.name)}
                onChange={() =>
                  setState((current) => ({
                    ...current,
                    roles: toggleItem(current.roles, role.name),
                  }))
                }
              />
              <span>
                <strong>{getRoleLabel(role.name)}</strong>
                <small>{role.description ?? role.name}</small>
              </span>
            </label>
          ))}
        </div>
      </fieldset>
    </div>
  )
}
