# Runbooks de seguridad

## Reglas comunes

Severidad 1 incluye cuenta privilegiada comprometida, secreto productivo expuesto, vulnerabilidad critica explotable, bypass de WAF/origen o indisponibilidad por ataque. El responsable de guardia abre incidente, conserva `CorrelationId`, timestamps UTC y evidencia inmutable, y comunica por el canal corporativo. No copiar tokens, cookies ni datos personales a tickets.

## Phishing reportado

1. Confirmar usuario, hora, canal y URL sin abrir adjuntos en un equipo normal.
2. Revocar sesiones de la cuenta; si es privilegiada, retirar temporalmente el rol.
3. Cambiar contrasena, rotar codigos de recuperacion y volver a enrolar MFA si se divulgo el segundo factor.
4. Buscar logins, cambios de rol y acciones administrativas desde 24 h antes del evento.
5. Bloquear dominio/URL en correo y proxy, notificar a destinatarios y documentar alcance.

## Cuenta comprometida

1. Desactivar la cuenta o retirar roles; la aplicacion revoca sesiones al cambiar el estado.
2. Rotar contrasena, MFA, OAuth vinculados y cualquier credencial creada por el usuario.
3. Consultar `AuthenticationEvents`, `AuditLogs`, App Service y WAF por usuario, IP enmascarada y `CorrelationId`.
4. Revertir cambios no autorizados; conservar antes/despues.
5. Reactivar solo con aprobacion de dos personas y MFA comprobada.

## Fuga de credenciales o secreto detectado

1. Revocar/rotar primero; borrar del repositorio no invalida el secreto.
2. Identificar servicios y datos accesibles, revisar uso desde la fecha de primera exposicion.
3. Actualizar Key Vault/App Service settings y reiniciar de forma controlada.
4. Eliminar el secreto de archivos e historia segun el procedimiento Git acordado.
5. Ejecutar Gitleaks, dependencia, SAST y pruebas; registrar causa y control preventivo.

## Vulnerabilidad critica

1. Bloquear release y determinar si el componente/ruta vulnerable esta desplegado y alcanzable.
2. Aplicar mitigacion temporal en WAF o deshabilitar la funcion si existe exposicion activa.
3. Preparar parche y pruebas de regresion; desplegar primero en staging y ejecutar DAST focalizado.
4. Desplegar produccion con rollback preparado; verificar telemetria y version efectiva.
5. Cerrar solo con evidencia de scan limpio y, si correspondia, busqueda de indicadores de explotacion.

## Certificado proximo a vencer

1. La vigilancia diaria falla a 30, 14 y 7 dias para activar la notificacion de workflow; el mensaje y artifact distinguen preventivo, urgente y critico.
2. Confirmar estado del certificado administrado, validacion DNS/CNAME y propietario del dominio.
3. Corregir DNS o revalidar el dominio; no sustituir por un certificado autofirmado.
4. Verificar cadena, hostname, TLS 1.2/1.3 y fecha desde al menos dos redes.
5. Escalar a Severidad 1 si restan siete dias o hay fallo de renovacion.

## Actividad WAF anomala

1. Abrir la alerta y agrupar por `trackingReference`, regla, URI, pais e IP.
2. Distinguir ataque, scanner autorizado y falso positivo con logs de acceso/origen.
3. Para ataque, endurecer rate limit/bloqueo y vigilar impacto; para falso positivo, crear exclusion minima y temporal con ticket.
4. Nunca desactivar el WAF completo. Probar cualquier exclusion en staging.
5. Cerrar con grafico antes/despues, reglas modificadas y propietario de seguimiento.

## Certificado y WAF: escalamiento

Azure Monitor Action Groups envia alertas operativas por correo. GitHub Actions cubre expiracion TLS y DAST. Si el correo operativo no confirma recepcion en 15 minutos para Severidad 1, escalar al responsable de plataforma por el webhook/canal corporativo configurado fuera del repositorio.
