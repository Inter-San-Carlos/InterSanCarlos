# Matriz de aceptacion y validacion externa

| Control | Evidencia automatica | Evidencia de entorno requerida |
|---|---|---|
| MFA en roles obligatorios | `MfaAuthenticationFlowTests`: bloqueo sin MFA, desafío vinculado, TOTP, replay, expiración, cinco intentos y recovery de un uso; API de cumplimiento | export con 100% conforme y prueba TOTP/recovery en staging |
| Sesion privilegiada 4 h, no persistente | prueba real de Identity, cookie de sesión y registro con vencimiento de 4 h | inspeccion de cookie y registro de sesion en staging |
| HTTPS/TLS | Bicep con politica Front Door `TLS12_2023` (TLS 1.2 minimo y TLS 1.3 preferido), HSTS y workflow diario que falla a 30/14/7 dias | SSL Labs/sslscan, negociacion TLS 1.3 y 1.2, rechazo de TLS 1.0/1.1, redireccion HTTP, cadena valida y notificacion recibida |
| Headers globales | pruebas de HSTS/CSP/headers sobre respuestas 200, 400, 401 y 404; HSTS ausente en Development | `curl -I` sobre HTML, API y archivos estaticos publicados |
| Hosts/CORS | prueba de Host no permitido y origen CORS hostil sin headers de credenciales | repetición desde el dominio desplegado |
| CSRF | prueba de filtro global y `POST /api/auth/login` sin token rechazado con 400 | POST/PUT/DELETE con token valido aceptados en staging |
| Autenticacion/autorizacion | prueba arquitectónica enumera exactamente los 10 endpoints anónimos permitidos, fallback autenticado y permiso explícito en cada endpoint administrativo | matriz usuario/rol/permiso con cuentas de staging |
| Dependencias | `npm audit`, `dotnet list package` y artifacts | cero `critical`; excepciones prohibidas para release |
| SAST/secretos | CodeQL C#/JS y Gitleaks | cero critical; high en codigo nuevo bloquea rama |
| DAST | workflow ZAP contra staging que falla si falta URL/cookie y ante alertas ZAP; no se permite omision silenciosa | reporte autenticado/no autenticado revisado |
| WAF/bots/rate limit | Bicep en Prevention con reglas administradas y gate sobre 17 invariantes del ARM compilado | payloads OWASP y rafagas de prueba bloqueadas en staging |
| Auditoria/alertas | prueba de asignación privilegiada, revocación, `AuditLog`, `SECURITY_AUDIT` y `AdministrativeAccessChanged`; alertas por lockout, alto riesgo, revocacion y cinco logins fallidos/5 min | prueba de cambio de rol, rafaga de fallos, lockout, alto riesgo y alerta recibida |
| Correo | URLs canonicas HTTPS en configuracion | SPF, DKIM, DMARC y remitente verificados externamente |

## Alcance minimo de la revision externa

- Enumeracion y bypass de autenticacion local/externa.
- MFA: enrolamiento, replay, expiracion, fuerza bruta, recovery codes y cambio de contexto.
- Fijacion, robo, revocacion y duracion de sesion; cambios de rol durante una sesion.
- CSRF en cada accion con estado y callbacks externos.
- IDOR y escalamiento horizontal/vertical por permiso, club y equipo.
- Host header, CORS, CSP, HSTS, cache de respuestas sensibles y cookies.
- Inyeccion, XSS y URLs administrables/correos.
- Acceso directo al App Service, bypass de Front Door, WAF/rate limiting y TLS.

Todos los findings `critical` y `high` se corrigen y vuelven a probar antes del release. El reporte final incluye brecha original, control, evidencia, riesgo residual, propietario y fecha del backlog posterior.

## Bloqueos de release

No publicar si existe una cuenta privilegiada no conforme, un finding critical/high sin aceptacion ejecutiva documentada, origen directo accesible, WAF fuera de Prevention, certificado dentro de siete dias, `AllowedHosts=*`, CORS abierto, URL canonica HTTP o evidencia automatica ausente.
