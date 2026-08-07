# Inter Glass Performance UI

## Objetivo

Inter Glass Performance UI combina una estructura minimalista con vidrio
controlado. La proporcion de referencia es 75 % minimalismo y 25 % glass.
El vidrio comunica contexto, navegacion y profundidad; no reemplaza las
superficies de lectura operativa.

## Materiales

### Glass

Se usa en login, placa de marca, topbar, sidebar, drawer movil, menu de
usuario, paleta de comandos, modales y paneles de resumen. Sus variantes son
`light`, `dark` y `gold`; las intensidades son `subtle`, `medium` y `strong`.

### Solid

Se usa en registro local, formularios extensos, proveedores vinculados,
sesiones, tablas y futuros contenidos medicos o de permisos. Su fondo se
mantiene entre 98 % y 100 % de opacidad.

### Transparent

Se reserva para encabezados, agrupaciones de pagina y controles que no
necesitan un contenedor adicional.

## Tokens

Los tokens viven en `src/design-system/tokens/theme.css`. Incluyen fondos de
aplicacion, vidrio claro/oscuro/dorado, blur de 10 a 26 px, dos niveles de
sombra y radios de 12 a 24 px. El dorado se limita a foco, seleccion y
acentos de marca.

## Shell

El registro central `src/app/navigation/navigation.ts` contiene las rutas y
sus permisos. Solo se renderizan destinos implementados y autorizados; los
modulos futuros permanecen registrados, pero no crean enlaces muertos.

En escritorio el sidebar oscuro puede contraerse. En resoluciones menores a
1024 px se reemplaza por un drawer. La topbar flotante contiene breadcrumbs,
paleta de comandos y menu de usuario.

## Accesibilidad

- Los overlays cierran con Escape y restauran el foco previo.
- Modal y drawer contienen el foco mientras estan abiertos.
- Los controles tactiles principales miden al menos 44 px.
- El foco usa un anillo dorado visible y no depende solo del color.
- `prefers-reduced-motion` elimina animaciones.
- `prefers-reduced-transparency` y `prefers-contrast: more` vuelven opacos
  los materiales.
- Navegadores sin `backdrop-filter` reciben fondos claros u oscuros opacos.

## Limites

No se usan efectos glass por fila, sombras individuales en listados, glow,
gradientes multicolor ni transparencias sobre formularios densos. Los CRUD de
jugadores, evaluaciones, partidos y entrenamientos quedan fuera de esta fase.

## Validacion visual

Se revisaron login, registro y Centro de seguridad en 390 x 844, 768 x 1024,
1366 x 768 y 1920 x 1080. Tambien se revisaron la paleta de comandos a 1366 px
y el drawer a 390 px. Las capturas quedan en
`src/InterSanCarlos.Web/tests/e2e/screenshots`.

Durante la inspeccion se corrigieron la herencia accidental de la fuente del
navegador, el salto del avatar a una segunda fila en 768 px y el momento de
captura de los overlays para no evaluarlos durante su animacion de entrada.

Grecko no se incorpora mientras no exista una fuente web licenciada; los
titulos usan Raleway 800 como fallback oficial. Los modulos futuros permanecen
inactivos en el registro central hasta que tengan rutas funcionales.
