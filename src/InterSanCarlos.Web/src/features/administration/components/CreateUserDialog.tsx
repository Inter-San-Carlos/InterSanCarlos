import type { Dispatch, FormEvent, SetStateAction } from 'react'
import { GlassModal } from '@/design-system/components/GlassModal'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import {
  UserAccessFields,
  UserDataFields,
} from '@/features/administration/components/UserFormSections'
import type { CreateUserState } from '@/features/administration/lib/administrationState'
import type { AdminRole } from '@/shared/types/administration'

type CreateUserDialogProps = {
  open: boolean
  state: CreateUserState
  setState: Dispatch<SetStateAction<CreateUserState>>
  roles: AdminRole[]
  busy: boolean
  errorMessage: string | null
  onSubmit: (event: FormEvent<HTMLFormElement>) => void
  onClose: () => void
}

export function CreateUserDialog({
  open,
  state,
  setState,
  roles,
  busy,
  errorMessage,
  onSubmit,
  onClose,
}: CreateUserDialogProps) {
  return (
    <GlassModal
      open={open}
      onClose={onClose}
      title="Crear usuario"
      className="ops-create-user-dialog"
      size="wide"
    >
      <form className="ops-dialog-layout" onSubmit={onSubmit}>
        <div className="ops-dialog-scroll">
          {errorMessage ? (
            <StatusMessage tone="error" message={errorMessage} />
          ) : null}
          <UserDataFields
            idPrefix="create-user"
            state={state}
            setState={setState}
            showPassword
          />
          <UserAccessFields state={state} setState={setState} roles={roles} />
        </div>

        <div className="ops-dialog-actions">
          <span>La verificacion por correo queda activa por defecto.</span>
          <div>
            <Button variant="secondary" onClick={onClose}>
              Cancelar
            </Button>
            <Button type="submit" disabled={busy || state.roles.length === 0}>
              {busy ? 'Creando...' : 'Crear usuario'}
            </Button>
          </div>
        </div>
      </form>
    </GlassModal>
  )
}
