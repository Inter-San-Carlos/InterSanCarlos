# Reporte de cierre de brechas de seguridad

Fecha de corte del repositorio: `2026-08-07`.

Este documento separa evidencia comprobada en código de la evidencia que solo puede obtenerse tras desplegar. Ningún control de entorno se considera cerrado por la mera existencia del template.

| Brecha inicial | Control implementado | Evidencia actual | Estado de entorno |
|---|---|---|---|
| Roles privilegiados podían operar sin segundo factor | MFA obligatorio para `super_admin`, `admin_club`, `medical_staff`; alta de rol bloqueada sin MFA; desafío TOTP/recovery opaco, 5 min/5 intentos | `MfaAuthenticationFlowTests`, endpoint `/api/admin/users/mfa-compliance` y procedimiento de rollout | Pendiente exportar y regularizar las cuentas reales antes del corte |
| Sesiones administrativas equivalentes a sesiones normales | 4 h máximo, sin persistencia; cambio de rol/estado y reset de contraseña revocan sesiones | prueba Identity verifica expiración y ausencia de `Expires`/`Max-Age`; prueba administrativa verifica revocación | Pendiente inspección en staging |
| Hardening limitado al arnés de autenticación | middleware global CSP/headers, HSTS no-Development, hosts/URLs canónicas validados, CORS deshabilitado y mismo origen | pruebas sobre 200/400/401/404, Host hostil, CORS hostil, Development y paquete API+SPA | Pendiente prueba desde Front Door y escaneo TLS |
| Cobertura de endpoints no demostrada | fallback autenticado, antiforgery global y permisos administrativos dinámicos | prueba arquitectónica fija la lista anónima y enumera todos los endpoints administrativos; pruebas runtime CSRF/auth | Pendiente matriz funcional con usuarios reales de staging |
| Sin perímetro productivo reproducible | Front Door Premium, política TLS `TLS12_2023`, certificado administrado, WAF Prevention, DRS 2.1, Bot Manager 1.1, rate limits, origen restringido por service tag y `X-Azure-FDID` | Bicep y parámetros compilan; gate inspecciona 17 invariantes del ARM; wrapper exige `what-if` y valores reales | Pendiente despliegue, DNS y pruebas de TLS/bypass/WAF |
| Sin evidencia automática por release | dependencias, Gitleaks, CodeQL C#/JS con gate High/Critical, ZAP autenticado/no autenticado, TLS y artifacts; DAST/TLS fallan si falta configuracion en vez de omitirse | workflows validados con `actionlint`; scripts probados localmente cuando aplica | Pendiente ejecutar en un repositorio GitHub y proteger `main` |
| Auditoría sin alertamiento consolidado | logs estructurados, diagnostics, consultas, Action Group correo/webhook, alerta por cinco logins fallidos/5 min y Workbook | prueba de `AuditLog` y señales `SECURITY_AUDIT`/`AdministrativeAccessChanged`; Bicep compila | Pendiente desplegar y confirmar recepción de cada alerta |
| Respuesta a incidentes y gobierno no formalizados | runbooks, recertificación mensual, inventario de cookies y matriz de aceptación | documentación versionada en `docs/security` | Pendiente asignar nombres de responsables y ejecutar simulacro |

## Evidencia local más reciente

- `dotnet test InterSanCarlos.sln --configuration Release`: 21 pruebas aprobadas.
- Frontend: 22 pruebas aprobadas, lint y build aprobados.
- `npm audit --audit-level=high`: cero vulnerabilidades.
- auditoría NuGet transitiva: cero vulnerabilidades.
- Gitleaks 8.30.1 sobre el directorio: cero secretos.
- Bicep 0.45.15: template, staging y production compilan.
- gate del ARM compilado: 17/17 invariantes de Azure aprobados.
- `actionlint` 1.7.12: cuatro workflows válidos.
- preflight: DAST/TLS no se omiten sin variables y el wrapper bloquea el buzon operativo sin resolver.
- politica de expiracion TLS: limites 30/14/7 probados y configurados como fallo notificable.
- publish de producción: API y SPA presentes; `/auth-test` ausente.

Los artifacts de cada ejecución de GitHub, exportes MFA, resultados WAF/TLS, prueba de correo y reporte externo deben anexarse al ticket de release. No se permite reemplazarlos por capturas sin timestamp o afirmaciones manuales.

## Riesgos residuales y propietarios requeridos

| Riesgo o acción | Propietario requerido | Criterio de cierre |
|---|---|---|
| Nombres de App Service y despliegue Azure | Plataforma | `what-if` aprobado, staging desplegado y origen directo 403 |
| Cuentas privilegiadas existentes | Seguridad/administración | export con 100% `isCompliant=true` |
| DNS, certificado y correo | Plataforma/correo | publicar `www`/`staging`; probar certificado y alertas 30/14/7; validar DKIM y alineacion; elevar DMARC observado en `p=none` a `p=quarantine` y luego `p=reject` |
| Branch protection y secretos/variables DAST | Administrador GitHub | checks obligatorios sin bypass ordinario |
| Prueba de penetración | Proveedor independiente | critical/high corregidos y retest aprobado |
| Simulacro operativo | Guardia de seguridad | alertas recibidas y runbook ejecutado con tiempos registrados |
