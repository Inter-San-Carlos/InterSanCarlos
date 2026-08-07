# Administracion operativa

## Objetivo

La administracion deja de ser una pagina CRUD monolitica. La experiencia se
divide en tres espacios orientados a tareas: directorio de usuarios, modelos
de acceso y trazabilidad. Cada espacio se abre con `view` en la URL para
permitir navegacion directa sin cargar informacion que el usuario no necesita.

La URL local es:

```text
https://localhost:5173/seguridad/administracion?view=users
```

Las vistas disponibles son `users`, `roles` y `audit`. Solo se muestran si
el usuario posee `users.view`, `roles.view` o `audit.view`, respectivamente.

## Escala

El directorio usa paginacion, filtros y ordenamiento en el servidor. Ya no
carga todas las cuentas ni sus detalles al entrar. El perfil completo y su
actividad se consultan al seleccionar una persona.

```text
GET /api/admin/users/search
  search, status, role, sort, direction, page, pageSize

GET /api/admin/audit
  search, source, action, recordId, dateFrom, dateTo, page, pageSize

GET /api/admin/audit/export
  los mismos filtros de auditoria; respuesta CSV
```

Los endpoints anteriores `/api/admin/users` y `/api/admin/audit/recent` se
mantienen por compatibilidad. No se agregaron migraciones de base de datos.

## Directorio

La tabla mantiene encabezados, total real, filtros compactos y paginacion.
En movil cada fila se transforma en un registro legible sin reducir la tabla
a una columna horizontal. Se distinguen cuenta activa, correo pendiente,
roles, ultimo acceso y sesiones activas.

El perfil se abre bajo demanda y separa `Datos`, `Acceso` y `Actividad`.
Los cambios sin guardar requieren confirmacion antes de cerrar. Una cuenta
nueva inicia con correo sin confirmar para conservar el flujo de validacion
mediante enlace enviado al correo.

Una cuenta puede desactivarse para impedir acceso sin perder su historial o
eliminarse de forma logica. La eliminacion revoca sesiones activas, retira
roles y conserva la trazabilidad. No se permite que un administrador se
elimine a si mismo ni eliminar al ultimo superadministrador.

## Roles

La lista muestra personas asignadas y cantidad de permisos antes de abrir el
rol. El editor separa descripcion, vigencia y matriz de permisos. Cada modulo
de permisos es colapsable y muestra el total asignado sin obligar a recorrer
toda la matriz. Los roles del sistema son de solo lectura porque el seeder los
restaura en cada inicio; pueden duplicarse para crear una variante editable.
Los roles personalizados pueden modificarse, desactivarse y eliminarse si no
tienen usuarios asignados.

La cantidad de personas afectadas funciona como control de impacto antes de
modificar permisos compartidos.

## Trazabilidad

La auditoria unifica cambios administrativos y eventos de autenticacion:
inicios de sesion correctos o fallidos, bloqueos, MFA, confirmaciones de
correo, vinculacion de proveedores, revocaciones, altas, cambios y bajas.
Admite busqueda, origen, accion y rango de fechas. Cada evento muestra actor,
resultado, fecha y entidad, y permite expandir valores anteriores y nuevos.
Los datos de IP enmascarada, registro, riesgo y correlacion quedan en el
detalle tecnico, no en la lectura principal.

La vista puede exportar exactamente los filtros aplicados a CSV UTF-8. La
exportacion se limita a 50.000 eventos para proteger memoria y tiempo de
respuesta; volumenes mayores requeriran un proceso asincrono.

La actividad de un perfil usa el mismo contrato con `recordId`, evitando
filtrar en el navegador una coleccion global de eventos.

## Validacion

Se reviso el directorio en 390 x 844, 768 x 1024, 1366 x 768 y 1920 x 1080.
Tambien se inspeccionaron perfil con actividad, roles y auditoria a 1366 px.
Las capturas se encuentran en
`src/InterSanCarlos.Web/tests/e2e/screenshots/administration-*.png`.

La suite administrativa prueba total paginado de 284 cuentas, busqueda,
carga de perfil, actividad por registro, edicion y eliminacion segura de
roles, exportacion, eliminacion de usuarios y navegacion por URL. Los helpers
unitarios prueban diferencias de auditoria, payloads incompletos y el estado
inicial de confirmacion de correo.

## Riesgos pendientes

Los filtros no se conservan aun en la URL; solo el espacio activo se puede
compartir. Las acciones masivas deben agregarse cuando exista un caso de uso
aprobado y endpoints especificos. La linea unificada combina dos fuentes en
memoria para cada pagina; si el historial crece de forma significativa debe
migrarse a una vista o consulta unificada en base de datos.

Toda funcionalidad nueva debe registrar sus mutaciones con el servicio
central `IAuditLogService`. La infraestructura ya captura los eventos de
autenticacion, pero no se debe asumir que una operacion futura queda auditada
si su servicio de aplicacion no emite el evento correspondiente.
