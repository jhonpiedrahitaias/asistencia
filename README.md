# Asistencia a pasajeros — corte vertical

API para registrar y consultar las solicitudes de asistencia de un vuelo, en .NET 10 con arquitectura hexagonal y SQLite.

## Requisitos

- SDK de .NET 10 (`dotnet --version` muestra `10.0.x`)
- Git

## Instalar y ejecutar

```powershell
dotnet tool restore
dotnet run --project src/Asistencia.Api
```

La API queda en `http://localhost:5080`. En desarrollo, al arrancar crea la base `src/Asistencia.Api/asistencia.db`, aplica las migraciones y, si está vacía, siembra los vuelos de ejemplo y 412 solicitudes sintéticas en AN8120.

Las horas de los vuelos son relativas al momento de sembrar. Para sembrar de nuevo con la hora actual (con la API detenida):

```powershell
dotnet run --project src/Asistencia.Api -- sembrar
```

## Usuarios simulados (solo desarrollo)

| Token | Rol | Puede |
|---|---|---|
| `token-agente-andina-desarrollo` | `AGENTE_AEROLINEA` (AN) | registrar y consultar vuelos AN |
| `token-coordinador-desarrollo` | `COORDINADOR` | consultar todos los vuelos; no registra |

Están en `src/Asistencia.Api/appsettings.Development.json`. Fuera de desarrollo no hay usuarios configurados, así que todo responde 401.

## Probar a mano (PowerShell)

```powershell
$agente = @{ Authorization = "Bearer token-agente-andina-desarrollo" }
$url = "http://localhost:5080/api/v1/vuelos/AN8120/solicitudes-asistencia"

# Consultar
(Invoke-RestMethod $url -Headers $agente).elementos.Count

# Registrar
$cuerpo = @{
  pasajero = @{ nombres = "Liam"; apellidos = "O'Connor"; tipoDocumento = "PA"; numeroDocumento = "XK4827731" }
  codigoServicio = "BLND"; acompanante = $false
  observaciones = "Prefiere indicaciones verbales <sin perro guía>."
} | ConvertTo-Json
Invoke-RestMethod -Method Post $url -Headers $agente -ContentType "application/json; charset=utf-8" `
  -Body ([Text.Encoding]::UTF8.GetBytes($cuerpo))
```

## Contrato

Base `/api/v1`.

| Método y ruta | Respuesta |
|---|---|
| `POST /vuelos/{codigoVuelo}/solicitudes-asistencia` | `201` con la solicitud |
| `GET /vuelos/{codigoVuelo}/solicitudes-asistencia` | `200 {"elementos": [...]}`, lo más reciente primero |

Errores: `{"codigo": "...", "mensaje": "...", "campos": [{"campo": "pasajero.numeroDocumento", "mensaje": "..."}]}`

| Estado | `codigo` | Cuándo |
|---|---|---|
| 400 | `VALIDACION` | datos inválidos o JSON ilegible |
| 401 | `NO_AUTENTICADO` | sin token válido |
| 403 | `SIN_PERMISO` | el coordinador registra, o el vuelo es de otra aerolínea |
| 404 | `VUELO_NO_EXISTE` | |
| 409 | `SOLICITUD_DUPLICADA` | ya existe ese pasajero y servicio en el vuelo, con datos distintos (extensión) |
| 422 | `VUELO_CERRADO` | el vuelo salió |
| 500 | `ERROR_INTERNO` | sin detalles internos (extensión) |

Reenvíos: repetir un `POST` idéntico devuelve `201` con la solicitud original (mismo `id`), sin duplicarla.

## Pruebas

Todas, con un solo comando:

```powershell
dotnet test
```

Medición de rendimiento con las cifras a la vista (p95 con 412 solicitudes y 14 clientes simultáneos):

```powershell
dotnet test -c Release --filter Categoria=Rendimiento --logger "console;verbosity=detailed"
```

## Estructura

```text
src/Asistencia.Domain          reglas de negocio, sin dependencias
src/Asistencia.Application     casos de uso y puertos
src/Asistencia.Infrastructure  adaptador de salida: EF Core + SQLite, migraciones y semilla
src/Asistencia.Api             adaptador de entrada: HTTP, autenticación y errores
tests/Asistencia.Tests         dominio, validación compartida, API, privacidad y rendimiento
contratos/                     casos de validación que comparten servidor y cliente
```

## Migraciones

```powershell
dotnet ef migrations add NombreDelCambio --project src/Asistencia.Infrastructure --startup-project src/Asistencia.Api --output-dir Persistencia/Migraciones
```