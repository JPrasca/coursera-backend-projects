# KI: Entornos de Bases de Datos con Docker para .NET & Entity Framework Core

## Metadatos
- **Categoría:** Backend / .NET / Docker
- **Propósito:** Guía de referencia rápida para aprovisionar motores de bases de datos relacionales en contenedores Docker para desarrollo local con EF Core.
- **Compatibilidad:** macOS (Apple Silicon / Intel), Linux, Windows.

---

## 1. Detección del Motor en el Curso (.NET)
Para saber qué motor requiere tu proyecto, revisa `Program.cs` o el archivo `.csproj`:

| Método en `Program.cs` | Paquete NuGet en `.csproj` | Motor Requerido |
| :--- | :--- | :--- |
| `options.UseSqlServer(...)` | `Microsoft.EntityFrameworkCore.SqlServer` | **SQL Server** |
| `options.UseNpgsql(...)` | `Npgsql.EntityFrameworkCore.PostgreSQL` | **PostgreSQL** |
| `options.UseSqlite(...)` | `Microsoft.EntityFrameworkCore.Sqlite` | **SQLite (No requiere Docker)** |

---

## 2. Configuración Docker Compose (`docker-compose.yml`)

Puedes usar este archivo unificado activando el servicio que requieras:

```yaml
version: '3.8'

services:
  # ==========================================
  # OPCIÓN A: Microsoft SQL Server 2022
  # ==========================================
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: mssql-dev
    environment:
      - ACCEPT_EULA=Y
      - MSSQL_SA_PASSWORD=SuperSecurePass123! # Requiere: Mayús, minús, número y símbolo
    ports:
      - "1433:1433"
    volumes:
      - mssql_data:/var/opt/mssql

  # ==========================================
  # OPCIÓN B: PostgreSQL 16
  # ==========================================
  postgres:
    image: postgres:16-alpine
    container_name: postgres-dev
    environment:
      - POSTGRES_USER=postgres
      - POSTGRES_PASSWORD=postgres
      - POSTGRES_DB=devdb
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  mssql_data:
  postgres_data:
```

### Comandos de Ejecución
- Levantar SQL Server: `docker compose up -d sqlserver`
- Levantar PostgreSQL: `docker compose up -d postgres`
- Detener servicios: `docker compose down`

---

## 3. Cadenas de Conexión (`appsettings.Development.json`)

### Para SQL Server:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=CursoEfDb;User Id=sa;Password=SuperSecurePass123!;TrustServerCertificate=True;"
  }
}
```
> **Nota Crítica (macOS/Docker):** `TrustServerCertificate=True;` es obligatorio para evitar errores de certificado SSL autofirmado en local.

### Para PostgreSQL:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=devdb;Username=postgres;Password=postgres"
  }
}
```

---

## 4. Comandos Esenciales de EF Core CLI

Asegúrate de tener instalada la herramienta:
```bash
dotnet tool install --global dotnet-ef
```

Workflow habitual de migraciones:
1. Crear una migración:
   ```bash
   dotnet ef migrations add InitialCreate
   ```
2. Aplicar migraciones al contenedor activo:
   ```bash
   dotnet ef database update
   ```
3. Revertir última migración aplicada:
   ```bash
   dotnet ef database update <NombreMigracionAnterior>
   ```

---

## 5. Gotchas & Casos Especiales (macOS / Apple Silicon)
- **SQL Server en ARM64:** La imagen `mcr.microsoft.com/mssql/server:2022-latest` funciona bajo emulación Rosetta 2 dentro de Docker Desktop. Asegúrate de tener activa la opción *Use Rosetta for x86/amd64 emulation on Apple Silicon* en Docker Desktop Settings -> General.
- **Alternativa nativa ligera:** Si SQL Server consume demasiada RAM o da fallos de emulación, la imagen `mcr.microsoft.com/azure-sql-edge` ofrece soporte ARM nativo compatible con las APIs comunes de SQL Server.
