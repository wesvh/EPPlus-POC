# ExcelRunner

Microservicio ASP.NET Core (.NET 8) que recalcula una plantilla Excel en memoria usando EPPlus. Expone `POST /run` para recibir JSON de inputs, escribirlos en la plantilla, ejecutar `Calculate()` y devolver outputs configurados; incluye `GET /health`.

## Arquitectura
- **Domain**: configuracion de plantilla, mapeos de celdas y modelos de resultado.
- **Application**: DTOs, orquestador `TemplateRunner` (validacion/conversion), contrato `IExcelTemplateEngine`.
- **Infrastructure**: implementacion EPPlus (`ExcelTemplateService`), carga de plantilla, escritura de inputs, lectura de outputs, manejo de errores/logs.
- **API**: controllers (`/run`, `/health`), wiring DI, validacion de modelo y Swagger.

## Configuracion de la plantilla
- Ruta por defecto: `ExcelRunner.Api/Templates/FinancialTemplate.xlsx`.
- Hoja esperada `Inputs` con columnas `Parameter | Value | Description`:
  - Inputs (columna Value): `InitialValue` (B2), `GrowthRate` (B3), `Volatility` (B4), `SeasonalityAmplitude` (B5), `SeasonalityPeriod` (B6), `DiscountRateAnnual` (B7), `TaxRate` (B8), `MaxPeriods` (B9).
  - Outputs (columna Value, seccion Output): `TotalPresentValue` (B11), `FinalStateValue` (B12), `AvgRollingPV_Last1000` (B13).
- Si tus celdas difieren, ajusta los campos `Range` en `ExcelTemplate` usando direcciones tipo `Inputs!B2`.
- Archivo de config: `ExcelRunner.Api/appsettings.json` o `appsettings.Development.json` bajo la seccion `ExcelTemplate`. Ajusta `TemplatePath`, `Inputs` y `Outputs` si tus celdas difieren. `CreateSampleIfMissing` esta en `false` para no tocar tu plantilla; ponlo en `true` para generar una plantilla de ejemplo minima.

## Endpoints y ejemplo de uso
- `GET /health`
- `POST /run`
```bash
curl -s -X POST http://localhost:8080/run \
  -H "Content-Type: application/json" \
  -d '{
    "inputs": {
      "InitialValue": 1000000,
      "GrowthRate": 0.015,
      "Volatility": 0.05,
      "SeasonalityAmplitude": 0.10,
      "SeasonalityPeriod": 12,
      "DiscountRateAnnual": 0.12,
      "TaxRate": 0.30,
      "MaxPeriods": 20000
    },
    "includeDetail": true
  }'
```
Respuesta estandar:
```json
{
  "success": true,
  "message": "Plantilla recalculada",
  "data": {
    "outputs": {
      "TotalPresentValue": 123.45,
      "FinalStateValue": 678.9,
      "AvgRollingPV_Last1000": 12.3
    },
    "errors": [],
    "detail": {
      "template": "FinancialTemplate.xlsx",
      "calculatedAtUtc": "...",
      "durationMs": 5.3
    }
  },
  "errors": []
}
```

## Ejecucion local
1) Ubica tu plantilla en `ExcelRunner.Api/Templates/FinancialTemplate.xlsx` (o ajusta `TemplatePath`).
2) `dotnet run --project ExcelRunner.Api` (usa `appsettings.Development.json`).
3) Prueba con el `curl` anterior.

## Docker
```
docker build -t excel-runner .
docker run -p 8080:8080 -v $(pwd)/ExcelRunner.Api/Templates:/app/Templates excel-runner
```

## Dev Container
- Requiere VS Code + Remote Containers (o Dev Containers).
- Archivo: `.devcontainer/devcontainer.json` usa `mcr.microsoft.com/dotnet/sdk:8.0` y ejecuta `dotnet restore`.
- Abre la carpeta en VS Code y selecciona "Reopen in Container" para iterar sin instalar SDK local.

## Pruebas
```
dotnet test
```

Ajusta logs/niveles en `appsettings*.json`. Para agregar mas outputs, anade rangos nombrados en el Excel y configuralos en la seccion `Outputs`.
