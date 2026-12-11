# OrderFlow — Despliegue y DevOps

## 📖 Descripción del Proyecto
Proyecto final (Capstone) del curso **Despliegue y DevOps** (Coursera / Microsoft). **OrderFlow** es una API RESTful de gestión de pedidos construida con **ASP.NET Core (.NET 10)**, **Entity Framework Core** y **SQLite**, diseñada con enfoque de seguridad, optimización de rendimiento, persistencia de estado entre sesiones, pruebas automatizadas con **NUnit** y empaquetado listo para despliegue.

### Capacidades implementadas
1. **Seguridad y RBAC:** Hashing con **BCrypt**, autenticación **JWT**, control de acceso por roles (`Admin` y `Customer`), protección **anti-IDOR** en pedidos, validación con Data Annotations, sanitización de texto (`InputSanitizer`), cabeceras de seguridad (`SecurityHeadersMiddleware`) y manejo global de excepciones (`GlobalExceptionMiddleware`).
2. **Lógica empresarial y gestión de estados:** Modelos relacionales (`User`, `Product`, `Order`, `OrderItem`, `CartItem`), carrito persistente en SQLite entre sesiones, checkout transaccional atómico con descuento/restauración de stock y máquina de estados (`Pending` → `Confirmed` → `Shipped` / `Cancelled`).
3. **Rendimiento y caché:** `ProductCacheService` sobre `IMemoryCache` con invalidación en O(1) por versión al crear/editar productos o procesar pedidos, consultas EF Core con `AsNoTracking()`, proyecciones directas a DTO, paginación e índices compuestos.
4. **DevOps y observabilidad:** Endpoint `/health` con verificación de SQLite (`DatabaseHealthCheck`), `Dockerfile` multi-stage con usuario no-root y `HEALTHCHECK`, `docker-compose.yml` con volumen persistente, configuración por variables de entorno sin secretos expuestos y workflow CI en [orderflow-ci.yml](../.github/workflows/orderflow-ci.yml).

## 📁 Estructura del Subproyecto
```text
08-deployment-devops/
├── OrderFlow.slnx
├── Dockerfile
├── docker-compose.yml
├── .gitignore
├── README.md
├── OrderFlow.API/
│   ├── Program.cs                         # DI, EF Core, MemoryCache, JWT/RBAC, HealthChecks, Swagger
│   ├── appsettings.json                   # Configuración base (sin secretos hardcodeados)
│   ├── OrderFlow.API.http                 # Colección de peticiones HTTP de prueba
│   ├── Controllers/
│   │   ├── AuthController.cs              # /api/auth/register, /login, /me
│   │   ├── ProductsController.cs          # /api/products (caché + CRUD Admin)
│   │   ├── CartController.cs              # /api/cart (estado persistente entre sesiones)
│   │   └── OrdersController.cs            # /api/orders (checkout, RBAC, anti-IDOR, estados)
│   ├── Data/
│   │   ├── OrderFlowDbContext.cs          # Esquema EF Core, relaciones e índices
│   │   ├── DatabaseSeeder.cs              # Seed idempotente + modo WAL en SQLite
│   │   └── DatabaseHealthCheck.cs         # Health check para /health
│   ├── DTOs/
│   ├── Middleware/
│   │   ├── GlobalExceptionMiddleware.cs
│   │   └── SecurityHeadersMiddleware.cs
│   ├── Models/
│   └── Services/
│       ├── PasswordService.cs
│       ├── JwtTokenService.cs
│       ├── ProductCacheService.cs
│       ├── CartService.cs
│       ├── OrderService.cs
│       ├── InputSanitizer.cs
│       ├── DomainExceptions.cs
│       └── ClaimsPrincipalExtensions.cs
└── OrderFlow.Tests/
    └── Tests/
        ├── OrderFlowWebApplicationFactory.cs
        ├── AuthAndRbacTests.cs            # Registro, login, RBAC y anti-IDOR
        ├── ValidationAndSecurityTests.cs  # /health, cabeceras, validación y sanitización XSS
        ├── CachingAndPerformanceTests.cs  # Hits/misses de IMemoryCache e invalidación
        └── OrderAndStatePersistenceTests.cs # Transacciones, estados y persistencia entre reinicios
```

## ⚙️ Cómo ejecutar y probar

### 1. Pruebas automatizadas (NUnit — 12 pruebas de integración)
```bash
cd 08-deployment-devops
dotnet test OrderFlow.slnx --configuration Release
```

### 2. Ejecución local con .NET CLI
Configura la clave JWT (mínimo 32 caracteres) y opcionalmente la contraseña del administrador inicial mediante variables de entorno o `dotnet user-secrets`:
```bash
cd 08-deployment-devops/OrderFlow.API
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "CambiaEstaClavePorUnaSecretaDeAlMenos32Caracteres!"
dotnet user-secrets set "SeedAdmin:Password" "AdminSegura2026!"
dotnet run
```
Con la API ejecutándose en entorno `Development`, Swagger UI queda disponible en `/swagger` y el health check en `/health`.

### 3. Ejecución con Docker Compose
Define las variables de entorno en tu sesión (o en un archivo `.env` local excluido por `.gitignore`) antes de levantar el servicio:
```bash
cd 08-deployment-devops
Jwt__Key="CambiaEstaClavePorUnaSecretaDeAlMenos32Caracteres!" \
SeedAdmin__Password="AdminSegura2026!" \
docker compose up --build
```
La API responderá en `http://localhost:8080/health`.
