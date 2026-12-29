# Validación local de la API

Usar .NET 9, Node 22 y una base PostgreSQL local descartable. Configurar `ConnectionStrings__DistriFlowDb`, `Jwt__Secret` y `Cors__AllowedOrigins__0` en el entorno. Consultar [la configuración](../../README.md#local-configuration) y [CI](../../.github/workflows/check.yml). Mantener las credenciales fuera de Git.

## Compilación, dominio y preparación

Desde la raíz del repositorio, comprobar que la conexión apunta a la base descartable. La API no aplica migraciones al iniciar.

```powershell
dotnet build DistriFlow-API.sln --configuration Release
dotnet run --project verification/DistriFlow.Domain.Checks --configuration Release
dotnet ef database update --project src/DistriFlow.Infrastructure --startup-project src/DistriFlow.Api --configuration Release --no-build
dotnet run --project src/DistriFlow.Api --configuration Release --no-build --launch-profile http
```

## Integración

En otra terminal con la misma conexión a PostgreSQL, usar el puerto que muestra la API. El perfil local HTTP usa 5106 y CI usa 5116. Las dos suites escriben datos sintéticos. La suite operativa también modifica sus propios registros directamente en PostgreSQL para comprobar casos de error.

```powershell
$env:STAGE3_API_URL = 'http://localhost:5106/api'
$env:OPERATIONAL_API_URL = $env:STAGE3_API_URL
node scripts/verify-stage-three.mjs
dotnet run --project verification/DistriFlow.Operational.Checks --configuration Release
```

El script sobrescribe `docs/validation/stage-three-api.json`, ignorado por Git. Registrar los resultados de cada entrega en su issue o PR. Consultar las [ejecuciones de CI](https://github.com/matiasmartinn/DistriFlow-API/actions) para verificar la rama y el commit correspondientes.

## Auditoría

Usar la restauración con auditoría configurada en CI. Si falla la conexión al origen o aparece NU1900, registrar la auditoría como pendiente y repetirla con acceso a NuGet.
