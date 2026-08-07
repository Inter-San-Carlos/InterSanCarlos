# Produccion segura en Azure

## Arquitectura fijada

La topologia productiva es de mismo origen: navegador -> `https://www.intersancarlos.com` -> Azure Front Door Premium + WAF -> Azure App Service. El frontend consume `/api` relativo. CORS permanece deshabilitado en produccion y staging no comparte credenciales con produccion.

El template [main.bicep](../../infra/azure/main.bicep) crea o configura:

- Front Door Premium con dominio personalizado y certificado administrado.
- Politica predefinida `TLS12_2023` en el dominio: minimo TLS 1.2, negociacion preferente de TLS 1.3 y suites ECDHE-GCM/TLS 1.3; redireccion HTTP a HTTPS; trafico al origen solo por HTTPS.
- WAF en `Prevention`, Microsoft Default Rule Set 2.1, Bot Manager 1.1 y rate limits global/de autenticacion.
- App Service restringido a `AzureFrontDoor.Backend` y al `X-Azure-FDID` de este perfil, con denegacion por defecto para evitar bypass del WAF.
- logs de Front Door, WAF y App Service en Log Analytics por 90 dias.
- Action Group por correo y alertas de bloqueos WAF, origen degradado, cinco o mas logins fallidos en cinco minutos y eventos administrativos/de autenticacion sensibles.
- Workbook de Security Operations con eventos sensibles, bloqueos WAF y estado HTTP del perimetro; se complementa con los artifacts CodeQL, dependencias, secretos, DAST y TLS de GitHub.

Los archivos `.bicepparam` contienen marcadores deliberados para el nombre real del App Service y el buzon operativo. El nombre del App Service se reemplaza mediante el argumento del wrapper; el buzon debe editarse en el archivo. El wrapper rechaza cualquier otro valor `replace-with-*` antes incluso del `what-if`.

## Despliegue

1. Ejecutar `./scripts/deployment/Invoke-SecureAzureDeployment.ps1 -EnvironmentName staging -ResourceGroup <rg> -AppServiceName <nombre-real>`. El wrapper hace `what-if` por defecto y rechaza marcadores `replace-with-*`.
2. Revisar especialmente el recurso `Microsoft.Web/sites/config`: la politica resultante debe conservar cualquier configuracion funcional necesaria y aplicar denegacion de origen por defecto.
3. Repetir el comando con `-Deploy` para ejecutar el despliegue incremental en staging.
4. Publicar los registros DNS de validacion y CNAME solicitados por Front Door para `staging.intersancarlos.com`.
5. Confirmar que el dominio `*.azurewebsites.net` devuelve `403` desde Internet y que el dominio de Front Door responde.
6. Ejecutar DAST, pruebas de WAF y pruebas TLS. Solo despues repetir el proceso con `main.production.bicepparam`.

Si existe un webhook corporativo, pasar `securityAlertWebhookConfig={"uris":["https://..."]}` como parametro seguro desde el sistema de despliegue; no guardar su URL en `.bicepparam` ni en artifacts.

## Configuracion de aplicacion obligatoria

Usar secretos de App Service o referencias a Key Vault; nunca versionarlos. Antes de iniciar con `ASPNETCORE_ENVIRONMENT=Production`, comprobar:

- `AllowedHosts=<dominio-publico>;<app-service>.azurewebsites.net`; ambos son explicitos porque Front Door usa el hostname del App Service al conectar al origen y `X-Forwarded-Host` restaura el host publico validado.
- `Cors__Enabled=false` y `Cors__AllowedOrigins__*` ausente para mismo origen.
- `LocalRegistration__PublicBaseUrl=https://www.intersancarlos.com`.
- `ExternalAuthentication__FrontendBaseUrl=https://www.intersancarlos.com`.
- `MfaPolicy__RequireMfaForHighRiskSessions=true`.
- `MfaPolicy__RequiredRoles` contiene `super_admin`, `admin_club` y `medical_staff`.
- `AuthenticationSessions__PrivilegedSessionDurationHours=4`.
- `AuthenticationSessions__AllowPersistentPrivilegedSessions=false`.
- SMTP, proveedores OAuth, base de datos e `InitialAdmin` se suministran por Key Vault/App Service settings. `DatabaseInitialization__SeedInitialData=false` en produccion.

La plantilla conserva los App Settings existentes y fija estos controles por entorno. La aplicacion rechaza el arranque no-Development si hosts, URL canonicas, MFA o sesiones privilegiadas quedan abiertos. Solo confia `X-Forwarded-*` fuera de desarrollo, bajo la restriccion de red que permite exclusivamente Front Door; HSTS, CSP y el resto de headers se aplican globalmente.

## Inventario de cookies

| Cookie | Grupo | Proposito | Emisor | Duracion maxima | Esencial |
|---|---|---|---|---|---|
| `__Host-ISC-Auth` | Estrictamente necesaria | Sesion local autenticada | API | 8 h normal; 4 h privilegiada; persistencia solo no privilegiada | Si |
| `__Host-ISC-External` | Operativa temporal | Correlacion del callback OAuth | API/Identity | 10 min | Si |
| `__Host-ISC-CSRF` | Estrictamente necesaria | Vincula el token antiforgery al navegador | API | Sesion del navegador | Si |

Todas usan prefijo `__Host-`, `Secure`, ruta `/` y sin atributo `Domain`; autenticacion y CSRF son `HttpOnly`. No se autorizan cookies analiticas ni trackers de terceros. Cualquier cookie futura exige registrar nombre, emisor, proposito, duracion y base de consentimiento antes del release.

## Correo y enlaces administrables

- Publicar SPF limitado a los emisores reales.
- Habilitar DKIM en el proveedor SMTP y verificar ambos selectores.
- Iniciar DMARC con reportes agregados, corregir fuentes no alineadas y avanzar a `p=quarantine`/`p=reject`.
- Mantener `FromAddress` en el dominio validado y revisar alineacion SPF/DKIM.
- Confirmacion y restablecimiento usan exclusivamente la URL canonica HTTPS configurada.
- No agregar editores de HTML administrable sin sanitizacion por lista permitida y pruebas XSS.

Estado DNS publico observado el `2026-08-07`: SPF existe con `include:_spf.mail.hostinger.com ~all`; DMARC existe pero permanece en `p=none`, por lo que solo monitorea; el selector DKIM operativo no fue proporcionado y no puede verificarse. Antes del release, confirmar que el flujo real pasa SPF y DKIM alineados, revisar reportes DMARC y mover la politica al menos a `p=quarantine` antes de `p=reject`. `www.intersancarlos.com` y `staging.intersancarlos.com` aun no resuelven.

## GitHub y evidencia

Proteger `main` y exigir `Security gates` y `CodeQL`. Bloquear bypass salvo cuenta de emergencia auditada. Configurar:

- variable obligatoria `STAGING_BASE_URL` para DAST;
- secreto de corta vida `STAGING_DAST_COOKIE`, rotado despues del scan;
- variable obligatoria `PRODUCTION_HOSTNAME` para vigilancia TLS diaria; el workflow falla a 30/14/7 dias y conserva el artifact con el nivel exacto;
- retencion de artifacts de seguridad al menos 30 dias.

Los workflows fallan si falta configuracion obligatoria (nunca omiten DAST o TLS silenciosamente), por secretos, vulnerabilidades npm `high`/`critical`, cualquier vulnerabilidad NuGet, fallos de pruebas/build, deriva de los invariantes compilados de Azure y hallazgos DAST que ZAP eleve a fallo. CodeQL debe usar la regla de proteccion de codigo para impedir findings nuevos `high` o `critical`.

## Validacion de salida

Ejecutar localmente:

Usar Node.js 24 (declarado en `src/InterSanCarlos.Web/.nvmrc`) y .NET SDK 10.

```text
dotnet test InterSanCarlos.sln --configuration Release
dotnet list InterSanCarlos.sln package --vulnerable --include-transitive
cd src/InterSanCarlos.Web
npm ci
npm audit --audit-level=high
npm run lint
npm test
npm run build
```

Ademas: validar TLS con SSL Labs/`sslscan`, confirmar HSTS y CSP con `curl -I`, probar rechazo de `Host` no aprobado, origen CORS no aprobado, payloads OWASP basicos, rate limiting y acceso directo al origen.
