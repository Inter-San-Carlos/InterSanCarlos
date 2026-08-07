const moduleLabels = [
  ['players.view', 'Jugadores'],
  ['evaluations.view', 'Evaluaciones'],
  ['matches.view', 'Partidos'],
  ['trainings.view', 'Entrenamientos'],
  ['injuries.view', 'Medico'],
  ['scouting.view', 'Scouting'],
  ['reports.view', 'Reportes'],
  ['users.view', 'Administracion'],
] as const

const roleLabels = new Map<string, string>([
  ['super_admin', 'Superadministrador'],
  ['admin_club', 'Administrador del club'],
  ['coach', 'Entrenador'],
  ['assistant_coach', 'Asistente tecnico'],
  ['medical_staff', 'Personal medico'],
  ['scout', 'Scout'],
  ['analyst', 'Analista'],
  ['player', 'Jugador'],
  ['parent', 'Encargado'],
  ['fan', 'Aficionado'],
  ['sponsor', 'Patrocinador'],
  ['guest', 'Invitado'],
])

export function getEnabledModuleLabels(permissions: readonly string[]) {
  return moduleLabels
    .filter(([permission]) => permissions.includes(permission))
    .map(([, label]) => label)
}

export function getRoleLabel(role: string) {
  return roleLabels.get(role) ?? role
}
