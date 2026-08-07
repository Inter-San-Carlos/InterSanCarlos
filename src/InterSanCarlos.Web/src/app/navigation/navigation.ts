import type { AppIconName } from '@/design-system/primitives/AppIcon'

export type NavigationItem = {
  id: string
  label: string
  description: string
  to: string
  icon: AppIconName
  permission?: string
  implemented: boolean
  keywords?: string[]
}

export const navigationRegistry: readonly NavigationItem[] = [
  {
    id: 'security-overview',
    label: 'Mi perfil',
    description: 'Cuenta, proveedores y sesiones',
    to: '/seguridad',
    icon: 'dashboard',
    implemented: true,
    keywords: ['cuenta', 'acceso'],
  },
  {
    id: 'players',
    label: 'Jugadores',
    description: 'Expedientes deportivos',
    to: '/jugadores',
    icon: 'user',
    permission: 'players.view',
    implemented: false,
  },
  {
    id: 'evaluations',
    label: 'Evaluaciones',
    description: 'Seguimiento de rendimiento',
    to: '/evaluaciones',
    icon: 'check',
    permission: 'evaluations.view',
    implemented: false,
  },
  {
    id: 'matches',
    label: 'Partidos',
    description: 'Calendario y resultados',
    to: '/partidos',
    icon: 'dashboard',
    permission: 'matches.view',
    implemented: false,
  },
  {
    id: 'trainings',
    label: 'Entrenamientos',
    description: 'Planificacion deportiva',
    to: '/entrenamientos',
    icon: 'dashboard',
    permission: 'trainings.view',
    implemented: false,
  },
  {
    id: 'medical',
    label: 'Medico',
    description: 'Seguimiento de lesiones',
    to: '/medico',
    icon: 'shield',
    permission: 'injuries.view',
    implemented: false,
  },
  {
    id: 'scouting',
    label: 'Scouting',
    description: 'Prospectos y observaciones',
    to: '/scouting',
    icon: 'search',
    permission: 'scouting.view',
    implemented: false,
  },
  {
    id: 'reports',
    label: 'Reportes',
    description: 'Informes operativos',
    to: '/reportes',
    icon: 'dashboard',
    permission: 'reports.view',
    implemented: false,
  },
  {
    id: 'administration',
    label: 'Administracion',
    description: 'Usuarios, roles y permisos',
    to: '/seguridad/administracion',
    icon: 'shield',
    permission: 'users.view',
    implemented: true,
  },
]

export function getVisibleNavigationItems(permissions: readonly string[]) {
  return navigationRegistry.filter(
    (item) =>
      item.implemented &&
      (!item.permission || permissions.includes(item.permission)),
  )
}

export function getNavigationItem(pathname: string) {
  return navigationRegistry.find((item) => item.to === pathname)
}
