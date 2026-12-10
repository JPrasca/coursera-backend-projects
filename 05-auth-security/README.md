# SafeVault - Seguridad y Autenticación con .NET

## 📖 Descripción del Proyecto
Subproyecto Capstone del curso **Seguridad y Autenticación** (Coursera / Microsoft). **SafeVault** es una aplicación web y API REST en **ASP.NET Core (.NET 10)** con **SQLite**, diseñada para almacenar datos de usuarios y secretos aplicando prácticas de codificación segura, autenticación, autorización basada en roles (RBAC) y pruebas automatizadas de seguridad con **NUnit**.

Integra las tres actividades del módulo:
1. **Actividad 1 — Código seguro y validación:** Formulario web ([`webform.html`](./SafeVault.API/wwwroot/webform.html)), esquema SQL ([`database.sql`](./database.sql)), validación por lista blanca y consultas SQL parametrizadas.
2. **Actividad 2 — Autenticación y Autorización (RBAC):** Hashing de contraseñas con **BCrypt**, emisión y validación de tokens **JWT**, y rutas restringidas por roles (`user` y `admin`).
3. **Actividad 3 — Depuración de vulnerabilidades:** Mitigación de **SQL Injection**, **XSS** (almacenado, reflejado y DOM), protección **anti-IDOR**, cabeceras HTTP de seguridad (`Content-Security-Policy`) y resumen técnico en [`SECURITY_SUMMARY.md`](./SECURITY_SUMMARY.md).

## 📁 Estructura del Subproyecto
```text
05-auth-security/
├── SafeVault.slnx
├── database.sql
├── README.md
├── SECURITY_SUMMARY.md
├── SafeVault.API/
│   ├── Controllers/
│   │   ├── WebFormController.cs   # POST /submit (Actividad 1)
│   │   ├── AuthController.cs      # /api/auth/register, /login, /me
│   │   ├── VaultController.cs     # /api/vault (roles: admin, user + anti-IDOR)
│   │   └── AdminController.cs     # /api/admin/* (solo rol admin)
│   ├── Data/
│   │   └── SafeVaultRepository.cs # Consultas SQLite 100% parametrizadas
│   ├── Middleware/
│   │   └── SecurityHeadersMiddleware.cs
│   ├── Models/
│   ├── Services/
│   │   ├── InputSanitizer.cs
│   │   ├── PasswordService.cs
│   │   └── JwtTokenService.cs
│   ├── wwwroot/
│   │   ├── webform.html
│   │   └── app.js
│   ├── SafeVault.API.http
│   └── Program.cs
└── SafeVault.Tests/
    ├── Helpers/
    │   └── SafeVaultWebFactory.cs
    └── Tests/
        ├── TestInputValidation.cs   # TestForSQLInjection, TestForXSS
        ├── TestAuthAndRbac.cs       # BCrypt, JWT, RBAC 401/403, anti-IDOR
        └── TestSecurityDebugging.cs # CSP/Headers, búsqueda segura, encoding XSS
```

## 🔐 Endpoints Principales

| Método | Ruta | Acceso | Descripción |
| :--- | :--- | :--- | :--- |
| `POST` | `/submit` | Público | Valida `username` y `email` del formulario web y guarda con consulta parametrizada |
| `POST` | `/api/auth/register` | Público | Registra usuario con contraseña fuerte (hash BCrypt) y rol `user` |
| `POST` | `/api/auth/login` | Público | Autentica credenciales y devuelve token JWT |
| `GET` | `/api/auth/me` | Autenticado | Devuelve perfil e identidad del token actual |
| `GET` / `POST` / `DELETE` | `/api/vault` | `user`, `admin` | Gestiona ítems confidenciales propios (bloquea IDOR con `403`) |
| `GET` | `/api/admin/dashboard` | `admin` | Panel administrativo protegido por RBAC |
| `GET` | `/api/admin/users` | `admin` | Lista usuarios registrados (sin exponer `PasswordHash`) |
| `GET` | `/api/admin/users/search?query=...` | `admin` | Búsqueda parametrizada con bloqueo de patrones SQLi/XSS |
| `PUT` | `/api/admin/users/{id}/role` | `admin` | Actualiza el rol (`admin` o `user`) de un usuario |

> **Usuario administrador inicial (solo desarrollo):** `safevault_admin` / `AdminSafe!2026` (configurado en `appsettings.Development.json` bajo `SeedAdmin`).

### 🔐 Gestión de secretos

- `appsettings.json` (configuración base / producción) **no contiene secretos**: `Jwt:Key` y `SeedAdmin:Password` están vacíos.
- `appsettings.Development.json` contiene valores **ficticios de demostración** para que `dotnet run` funcione sin pasos extra en el entorno `Development` (el que usa `launchSettings.json`).
- Si `Jwt:Key` o `SeedAdmin:Password` no están configurados, la aplicación falla con un error explícito en lugar de usar valores por defecto.
- Para usar valores propios en desarrollo, sobrescríbelos con `dotnet user-secrets` (tienen prioridad sobre `appsettings.Development.json`):
  ```bash
  cd 05-auth-security/SafeVault.API
  dotnet user-secrets init
  dotnet user-secrets set "Jwt:Key" "<clave-de-al-menos-32-caracteres>"
  dotnet user-secrets set "SeedAdmin:Password" "<contraseña-segura>"
  ```
- En cualquier otro entorno (p. ej. producción), defínelos con variables de entorno: `Jwt__Key` y `SeedAdmin__Password`.

## ⚙️ Cómo ejecutar y probar

1. **Ejecutar la API:**
   ```bash
   cd 05-auth-security/SafeVault.API
   dotnet run
   ```
   - Formulario web: `http://localhost:<PUERTO>/webform.html`
   - Swagger UI (en desarrollo): `http://localhost:<PUERTO>/swagger`

2. **Ejecutar las pruebas automatizadas de seguridad (NUnit):**
   ```bash
   cd 05-auth-security
   dotnet test
   ```
