# Rollout MFA y gobierno de acceso privilegiado

## Politica efectiva

`super_admin`, `admin_club` y `medical_staff` no reciben sesion si `TwoFactorEnabled` es falso. Si MFA esta activa, el login por contrasena emite un desafio opaco de cinco minutos, maximo cinco intentos y vinculado a huella de dispositivo/agente. Se admite TOTP o un codigo de recuperacion de un uso. Las cuentas con MFA o roles privilegiados no usan login externo directo: completan el flujo local con contrasena y MFA.

Las sesiones privilegiadas duran como maximo cuatro horas y nunca son persistentes. Cambiar rol o estado administrativo revoca las sesiones activas del usuario. Una cuenta privilegiada no puede deshabilitar MFA. Como el callback externo no completa sesiones protegidas por MFA, una cuenta creada solo por un proveedor OAuth debe establecer primero una contrasena local mediante el flujo verificado de restablecimiento; la API impide activar MFA sin `PasswordHash` para no bloquear permanentemente la cuenta.

## Inventario inicial

Con permiso `users.view`, consultar:

```text
GET /api/admin/users/mfa-compliance
```

La respuesta lista toda cuenta que tenga un rol obligatorio, su estado MFA y `isCompliant`. Guardar el JSON como evidencia fechada. El criterio de corte es cero cuentas activas con `isCompliant=false`.

## Regularizacion sin excepciones productivas

1. Para cada cuenta no conforme, retirar temporalmente los roles privilegiados y revocar sesiones.
2. El usuario inicia sesion con un rol no privilegiado y abre `/seguridad/mfa`.
3. Registra la clave en una aplicacion TOTP, confirma un codigo y guarda los 10 codigos de recuperacion fuera del dispositivo principal.
4. El responsable comprueba `twoFactorEnabled=true` y vuelve a asignar el rol necesario. La API rechaza la asignacion si MFA aun no esta activa.
5. Registrar responsable, justificacion, fecha de alta y fecha de recertificacion.

Para altas nuevas, crear primero con un rol no privilegiado, completar los pasos 2 y 3 y asignar despues el rol. La API no permite crear directamente una cuenta privilegiada. No desactivar `MfaPolicy` ni crear exclusiones temporales en produccion.

## Corte y verificacion

- Exportar el inventario antes y despues del corte.
- Probar que una cuenta privilegiada sin MFA recibe `403 Enrolamiento MFA requerido`.
- Probar TOTP correcto, TOTP incorrecto, expiracion, quinto intento, replay del token consumido y codigo de recuperacion de un uso.
- Confirmar vencimiento de cookie y registro `MfaChallenge`, `RecoveryCodeUsed`, `LoginSucceeded`.
- Confirmar que `rememberMe=true` no produce cookie persistente ni sesion mayor a cuatro horas para roles obligatorios.

## Recertificacion mensual

El propietario de seguridad exporta usuarios y roles el primer dia habil de cada mes. Por cada asignacion valida necesidad, jefe responsable, MFA, ultimo acceso y fecha de baja prevista. Quita privilegios sin justificacion y conserva la aprobacion durante 12 meses. Toda remocion debe mostrar auditoria y revocacion inmediata de sesiones.
