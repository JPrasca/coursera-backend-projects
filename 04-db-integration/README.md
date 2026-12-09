# Integración de Bases de Datos con Entity Framework Core

## 📖 Descripción del Módulo
Este subproyecto contiene las prácticas y ejemplos del módulo de **integración de bases de datos** con **.NET** y **Entity Framework Core**, combinando modelado relacional en SQLite y operaciones CRUD sobre MySQL en Docker.

## 🚀 Contenido incluido

### 1. [`CRUDWithMySQL`](./CRUDWithMySQL)
Aplicación de consola en .NET que ejecuta el ciclo completo **CRUD** (`Create`, `Read`, `Update`, `Delete`) sobre la entidad [`Product`](./CRUDWithMySQL/Models/Product.cs) usando [`ApplicationDbContext`](./CRUDWithMySQL/Models/ApplicationDbContext.cs):
- **Proveedor:** `Pomelo.EntityFrameworkCore.MySql` (`8.0.0`) apuntando a MySQL 8.0 (`ProductDB`).
- **Migraciones:** Migración inicial [`InitialCreate`](./CRUDWithMySQL/Migrations/20261111085244_InitialCreate.cs) y manifiesto local `dotnet-tools.json`.
- **Contenedor Docker:** [`docker-compose.yml`](./CRUDWithMySQL/docker-compose.yml) con el servicio `mysql` (`mysql:8.0`).

### 2. Modelado relacional `CompanyApi` ([`HRDbContext.cs`](./HRDbContext.cs))
Contexto de base de datos para SQLite (`Data Source=hr.db`) con:
- Entidades [`Department`](./Models/Department.cs) y [`Employee`](./Models/Employee.cs) con relación uno-a-muchos (`DeleteBehavior.Restrict`).
- Datos iniciales (*Seed Data*) configurados mediante `HasData` en `OnModelCreating`.

### 3. Guía de referencia Docker + EF Core
Consulta [`KI_DOCKER_EFCORE.md`](./KI_DOCKER_EFCORE.md) para ver configuraciones de Docker Compose, cadenas de conexión y comandos de `dotnet ef`.

## ⚙️ Cómo ejecutar `CRUDWithMySQL`

1. Levanta la base de datos MySQL con Docker:
   ```bash
   cd 04-db-integration/CRUDWithMySQL
   docker compose up -d
   ```
2. Aplica las migraciones y ejecuta la aplicación:
   ```bash
   dotnet ef database update
   dotnet run
   ```
