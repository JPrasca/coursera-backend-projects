# Coursera Backend Projects

Bienvenido a este repositorio. Aquí encontrarás una colección de proyectos desarrollados como parte de una ruta de aprendizaje en desarrollo Backend con C# y .NET impartida en Coursera.

## 📌 ¿Por qué un solo repositorio?

Originalmente, la idea era que cada uno de estos proyectos tuviera su propio repositorio independiente. Sin embargo, dado que todos son parte de la misma **ruta de aprendizaje de backend**, decidí unificarlos aquí. Esto me permite mantener un registro más organizado de mi evolución, progreso y aprendizaje continuo, desde los fundamentos hasta el desarrollo de APIs con .NET.

## 🚀 Proyectos incluidos

El repositorio está dividido en carpetas correspondientes a cada etapa o curso de la especialización. A continuación, un resumen de lo que encontrarás en cada una:

### 1. [Fundamentos](./01-fundamentos)
- **Proyecto:** `InventorySystem` (Sistema de Inventario)
- **Descripción:** Aplicación de consola en C# donde se aplican los conceptos más básicos y fundamentales del lenguaje: declaración de variables, tipos de datos, estructuras de control (if, switch, bucles) y lógica de programación básica.

### 2. [Programación en C#](./02-csharp-programming)
- **Proyecto:** `LibraryManager` (Gestor de Biblioteca)
- **Descripción:** Un proyecto más avanzado en consola enfocado en la **Programación Orientada a Objetos (POO)**. Implementa clases, objetos, encapsulamiento, manejo de colecciones (Listas, Diccionarios) y principios básicos para estructurar aplicaciones más robustas.

### 3. [Backend .NET](./03-backend-dotnet)
- **Proyecto:** `UserManagementAPI` (API de Gestión de Usuarios)
- **Descripción:** El paso al desarrollo web backend. Es una **API RESTful** construida con **ASP.NET Core** que implementa:
  - Operaciones CRUD (Crear, Leer, Actualizar, Eliminar).
  - Validaciones de entrada.
  - Manejo global de excepciones (`try-catch`).
  - Optimización de consultas y buenas prácticas de desarrollo de APIs.

### 4. [Integración de Bases de Datos](./04-db-integration)
- **Proyectos:** `CRUDWithMySQL` y modelado `HRDbContext` (`CompanyApi`)
- **Descripción:** Integración de bases de datos relacionales con **Entity Framework Core**:
  - **CRUDWithMySQL:** Aplicación de consola con EF Core, proveedor `Pomelo.EntityFrameworkCore.MySql`, migraciones (`InitialCreate`) y contenedor MySQL 8.0 mediante `docker-compose.yml`.
  - **HRDbContext (`CompanyApi`):** Modelado de entidades relacionadas (`Employee` y `Department`), configuración Fluent API (`DeleteBehavior.Restrict`) y *seed data* para SQLite.
  - Guía de referencia para entornos locales con Docker y EF Core CLI ([`KI_DOCKER_EFCORE.md`](./04-db-integration/KI_DOCKER_EFCORE.md)).

### 5. [Seguridad y Autenticación](./05-auth-security)
- **Proyecto:** `SafeVault` (API Web Segura + Suite de Pruebas NUnit)
- **Descripción:** Proyecto Capstone enfocado en seguridad en **ASP.NET Core** y **SQLite**. Implementa:
  - Validación estricta por lista blanca, codificación HTML y prevención de **SQL Injection** mediante consultas parametrizadas.
  - Autenticación con hashing **BCrypt** y tokens **JWT**, más autorización basada en roles (**RBAC**: `admin` / `user`) y protección anti-IDOR.
  - Mitigación de **XSS**, cabeceras de seguridad (`Content-Security-Policy`) y pruebas automatizadas de seguridad con **NUnit**.

### 6. [Optimización del Rendimiento y Escalabilidad](./06-performance-optimization)
- **Proyecto:** `WarehouseX` (Optimización SQL, EF Core y Suite de Pruebas NUnit)
- **Descripción:** Proyecto final de tuning y depuración sobre **SQLite** y **Entity Framework Core (.NET 10)**. Incluye:
  - **Estrategia de Optimización:** Diagnóstico de cuellos de botella en SQL, aplicación, depuración y monitoreo continuo.
  - **Optimización SQL:** Índices cubrientes (`IX_Products_Category_ProductID_ProductName`, `IX_Orders_ProductID_Quantity`), consulta revisada con CTE y verificación de planes con `EXPLAIN QUERY PLAN`.
  - **Optimización de Aplicación:** Eliminación de consultas N+1 mediante carga por lotes (`AsNoTracking` + `Dictionary`) y reducción de E/S con `StringBuilder`.
  - **Depuración y Estabilidad:** Validación defensiva de casos extremos, transacciones atómicas, manejo estructurado de excepciones y pruebas automatizadas con **NUnit**.

### 7. [Estructuras de Datos y Algoritmos](./07-algorithms)
- **Proyecto:** `TaskFlow` (Programador de tareas optimizado + Suite de Pruebas NUnit)
- **Descripción:** Proyecto final de optimización algorítmica en **.NET 10**, comparando cada componente antes y después:
  - **Árbol AVL** auto-balanceado: búsqueda, inserción y eliminación O(log n) garantizadas y consultas por rango.
  - **Cola de prioridad** con montículo binario (O(log n), heapify O(n), orden FIFO estable ante empates) en lugar de re-ordenar una lista en cada inserción.
  - **Ordenamiento** de Bubble Sort O(n²) a Merge Sort híbrido O(n log n) estable.
  - **Ejecutor de tareas depurado**: asíncrono, con aislamiento de errores, reintentos, timeouts, cancelación y logging estructurado (`ILogger`).
  - [Informe de rendimiento](./07-algorithms/docs/INFORME_RENDIMIENTO.md) con mediciones (hasta ~3 950x en la cola de prioridad) y [reflexión sobre la contribución del LLM](./07-algorithms/docs/REFLEXION_LLM.md).

### 8. [Despliegue y DevOps](./08-deployment-devops)
- **Proyecto:** `OrderFlow` (API REST de Gestión de Pedidos + Suite NUnit + Docker / CI)
- **Descripción:** Proyecto Capstone final en **.NET 10**, **ASP.NET Core** y **Entity Framework Core (SQLite)**. Implementa:
  - **Seguridad y RBAC:** Hashing **BCrypt**, autenticación **JWT**, roles (`Admin` / `Customer`), protección **anti-IDOR**, validación de entrada, sanitización anti-XSS y cabeceras HTTP de seguridad.
  - **Estado y Transacciones:** Carrito persistente entre sesiones, creación atómica de pedidos con descuento/restauración de inventario y máquina de estados (`Pending` → `Confirmed` → `Shipped` / `Cancelled`).
  - **Rendimiento:** Caché en memoria (`IMemoryCache`) con invalidación en O(1) por versión, consultas `AsNoTracking()`, proyecciones a DTO e índices compuestos.
  - **DevOps:** Endpoint `/health`, `Dockerfile` multi-stage, `docker-compose.yml`, flujo CI en GitHub Actions y 12 pruebas de integración con **NUnit**.

## 🛠️ Tecnologías y Herramientas utilizadas

- **Lenguaje:** C#
- **Framework:** .NET (ASP.NET Core para la API)
- **Entorno / IDE:** Visual Studio Code / Visual Studio
- **Pruebas de API:** Postman / herramientas integradas como Swagger (si aplica) u `.http` files.

## ⚙️ Cómo ejecutar los proyectos

Dado que cada carpeta es un proyecto de C# / .NET independiente, puedes ejecutarlos individualmente.

1. Clona el repositorio:
   ```bash
   git clone https://github.com/JPrasca/coursera-backend-projects.git
   ```
2. Navega al directorio del proyecto que deseas probar. Por ejemplo:
   ```bash
   cd coursera-backend-projects/03-backend-dotnet/UserManagementAPI
   ```
3. Ejecuta el proyecto usando la CLI de .NET:
   ```bash
   dotnet run
   ```

*(Nota: En el caso de la API, fíjate en la consola para ver en qué puerto de `localhost` se está ejecutando para poder hacer las peticiones HTTP).*

---

> **Nota:** Este repositorio es de carácter educativo y sirve como portafolio personal para demostrar los conocimientos adquiridos a lo largo de los cursos de Coursera.
