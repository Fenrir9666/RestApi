# RestApi

API ASP.NET Core para la aplicación de restaurante. El proyecto apunta a .NET 10 y usa SQL Server, JWT y CORS configurable.

## Requisitos

- .NET 10 SDK
- Acceso a una base de datos SQL Server configurada para la aplicación

## Ejecutar localmente

Desde la carpeta `RestApi`:

```powershell
dotnet restore
dotnet user-secrets set "ConnectionStrings:Restaurante" "Server=SERVIDOR;Database=BASE;User Id=USUARIO;Password=CONTRASENA;Encrypt=True;TrustServerCertificate=False;" --project .\RestApi.csproj
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:Key" $jwtKey --project .\RestApi.csproj
dotnet user-secrets set "Jwt:Issuer" "RestauranteApi" --project .\RestApi.csproj
dotnet user-secrets set "Jwt:Audience" "RestauranteApp" --project .\RestApi.csproj
dotnet user-secrets set "Jwt:MinutosExpiracion" "480" --project .\RestApi.csproj
dotnet run
```

Los comandos usan User Secrets para no guardar credenciales en el repositorio. Reemplaza los valores ilustrativos por los de tu entorno. La aplicación valida al iniciar que la conexión y la configuración JWT estén completas y que la clave tenga al menos 32 bytes.

En producción, configura esos valores en el proveedor de variables de entorno de MonsterASP:

- `ConnectionStrings__Restaurante`
- `Jwt__Key`
- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__MinutosExpiracion`
- `Cors__AllowedOrigins__0` y los orígenes adicionales que correspondan

Genera una clave JWT distinta para producción; no compartas la clave local. No publiques `appsettings.json` con valores reales. La plantilla `appsettings.example.json` no contiene secretos. Si una contraseña o clave anterior pudo quedar expuesta, rótala en el proveedor correspondiente; cambiar el archivo local no invalida credenciales ya expuestas. El host debe usar un runtime .NET 10 actualizado con las correcciones de seguridad vigentes.

## Frontend y despliegue

El frontend envía las llamadas al prefijo `/api`; el proxy SSR de Netlify las reenvía a `https://itqrestaurante.doasp.net`. Para desarrollo se puede definir `BACKEND_ORIGIN` como URL local, por ejemplo `http://localhost:5000`; el proxy solo permite HTTP para hosts locales. La redirección de respaldo en `netlify.toml` también usa HTTPS.

El despliegue requiere que el dominio de la API tenga TLS/HTTPS operativo en MonsterASP. Si HTTPS aún no está habilitado, la integración falla de forma segura: no se debe cambiar a HTTP público, especialmente para rutas de login y tokens.