# WarehouseX — Optimización del Rendimiento y Escalabilidad

## 📖 Descripción del Proyecto
Subproyecto final del curso **Optimización del rendimiento y escalabilidad** (Coursera / Microsoft). Implementa y verifica en **.NET 10**, **Entity Framework Core** y **SQLite** las cuatro actividades de optimización y depuración del sistema de gestión de pedidos **WarehouseX**:

1. **Actividad 1 — Estrategia de Optimización:** Diagnóstico de cuellos de botella en base de datos, código de aplicación, depuración y supervisión a largo plazo.
2. **Actividad 2 — Optimización de Consultas SQL:** Comparativa entre la consulta original ([`02_original_query.sql`](./sql/02_original_query.sql)) y la consulta revisada con índices cubrientes ([`03_optimized_query.sql`](./sql/03_optimized_query.sql)), verificando planes de ejecución mediante `EXPLAIN QUERY PLAN`.
3. **Actividad 3 — Optimización del Código de Aplicación:** Eliminación del patrón **N+1** y de E/S bloqueante en [`OrderProcessingService.cs`](./WarehouseX.App/Services/OrderProcessingService.cs) usando consulta única por lotes (`AsNoTracking` + `Dictionary<int, string>`) y `StringBuilder`.
4. **Actividad 4 — Depuración del Código de Aplicación:** Endurecimiento de `ProcessOrder` y envoltorio resiliente `TryProcessOrder` con validación de casos extremos (`null`, `Quantity <= 0`, producto inexistente, stock insuficiente), transacciones atómicas y pruebas automatizadas en **NUnit**.

## 📁 Estructura del Subproyecto
```text
06-performance-optimization/
├── WarehouseX.slnx
├── README.md
├── sql/
│   ├── 01_schema_and_seed.sql       # Esquema Products / Orders en SQLite
│   ├── 02_original_query.sql        # Consulta SQL original (Actividad 2)
│   └── 03_optimized_query.sql       # Índices cubrientes + consulta SQL revisada
├── WarehouseX.App/
│   ├── Data/
│   │   ├── WarehouseDbContext.cs    # Mapeo EF Core -> Products / Orders
│   │   ├── QueryCountInterceptor.cs # Interceptor para contar consultas SQL reales
│   │   └── DatabaseSeeder.cs        # Seed sintético (500 productos, 10 000 pedidos)
│   ├── Models/
│   │   ├── Product.cs
│   │   └── Order.cs
│   ├── Services/
│   │   ├── SqlTuningService.cs      # Benchmark SQL + EXPLAIN QUERY PLAN
│   │   └── OrderProcessingService.cs# Baseline vs Optimizado + Depuración
│   └── Program.cs                   # Demo comparativa en consola
└── WarehouseX.Tests/
    └── Tests/
        ├── SqlQueryTuningTests.cs   # Equivalencia SQL + uso de COVERING INDEX
        ├── OrderOptimizationTests.cs# Reducción de N consultas a 1 + salida idéntica
        └── OrderDebuggingTests.cs   # Validación completa de casos extremos
```

## 📊 Resultados Medidos (SQLite en memoria, 500 productos y 10 000 pedidos)

| Área | Baseline (Antes) | Optimizado / Depurado (Después) | Mejora observada |
| :--- | :--- | :--- | :--- |
| **Consulta SQL (`Electronics`)** | `1,303 ms` (`SCAN o` + `TEMP B-TREE FOR GROUP BY`) | `0,164 ms` (`COVERING INDEX` en ambas tablas) | **~7,9x más rápida**, sin escaneos completos |
| **Resumen de 500 pedidos** | `500` consultas SQL (`17,893 ms`) | `1` consulta SQL (`1,821 ms`) | **~9,8x más rápido**, **99,8 % menos viajes a BD** |
| **Procesamiento de pedidos** | `NullReferenceException` y fallos sin control | Validación de nulos, stock, límites y transacción | **0 caídas** ante casos extremos |

## ⚙️ Cómo ejecutar y probar

1. **Ejecutar la demo comparativa en consola:**
   ```bash
   cd 06-performance-optimization
   dotnet run --project WarehouseX.App/WarehouseX.App.csproj
   ```

2. **Ejecutar la suite automatizada de pruebas (NUnit):**
   ```bash
   cd 06-performance-optimization
   dotnet test
   ```
