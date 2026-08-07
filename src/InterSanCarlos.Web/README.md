# Inter San Carlos Web

Frontend React de la plataforma Inter San Carlos.

## Desarrollo local

La API y el frontend deben ejecutarse al mismo tiempo:

```powershell
dotnet run --project src/InterSanCarlos.Api --launch-profile https
```

```powershell
cd src/InterSanCarlos.Web
npm run dev
```

URLs locales:

- Frontend: `https://localhost:5173`
- API: `https://localhost:7124`

El proxy de Vite envia `/api` a la API y cambia el origen para que ASP.NET Core
genere los callbacks OAuth con el host de la API.

## OAuth local

Las consolas de los proveedores deben registrar exactamente estas URLs de
redireccion:

- Google: `https://localhost:7124/signin-google`
- Facebook: `https://localhost:7124/signin-facebook`

Las rutas anteriores pertenecen al middleware de autenticacion de ASP.NET Core.
Despues de validarlas, la API redirige al frontend mediante
`https://localhost:5173/auth/callback` o
`https://localhost:5173/auth/error`.

Las credenciales se configuran con secretos de usuario y no deben guardarse en
los archivos `appsettings`:

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "..." --project src/InterSanCarlos.Api
dotnet user-secrets set "Authentication:Google:ClientSecret" "..." --project src/InterSanCarlos.Api
dotnet user-secrets set "Authentication:Facebook:AppId" "..." --project src/InterSanCarlos.Api
dotnet user-secrets set "Authentication:Facebook:AppSecret" "..." --project src/InterSanCarlos.Api
```

Reinicie la API y Vite despues de cambiar la configuracion.

## Verificacion

```powershell
npm run build
npm test
npm run test:e2e
```
