# TaskFlow — Estructuras de Datos y Algoritmos

## 📖 Descripción del Proyecto
Proyecto final del curso **Estructuras de datos y algoritmos** (Coursera / Microsoft), módulo 5: *Optimización algorítmica y resolución avanzada de problemas*. Implementa en **.NET 10** un programador de tareas (**TaskFlow**) y entrega, para cada componente, la versión original y la optimizada, con pruebas automatizadas en **NUnit** y mediciones de rendimiento.

| # | Entregable | Implementación |
| :- | :--- | :--- |
| 1 | **Árbol binario optimizado** | [`AvlTree.cs`](./TaskFlow.App/DataStructures/AvlTree.cs): árbol AVL auto-balanceado (rotaciones simples y dobles), búsqueda iterativa O(log n) y consulta por rango O(log n + k). Baseline: [`UnbalancedBst.cs`](./TaskFlow.App/DataStructures/UnbalancedBst.cs). |
| 2 | **Programación de tareas optimizada** | [`PriorityTaskQueue.cs`](./TaskFlow.App/Scheduling/PriorityTaskQueue.cs): montículo binario O(log n), heapify O(n) para cargas masivas y orden estable (FIFO) a igual prioridad. Baseline: [`NaiveTaskQueue.cs`](./TaskFlow.App/Scheduling/NaiveTaskQueue.cs). |
| 3 | **Algoritmo de ordenamiento optimizado** | [`SortingAlgorithms.cs`](./TaskFlow.App/Sorting/SortingAlgorithms.cs): de Bubble Sort O(n²) a Merge Sort híbrido O(n log n), estable, con búfer único e insertion sort para subarreglos pequeños. |
| 4 | **Código de ejecución de tareas depurado** | [`TaskExecutor.cs`](./TaskFlow.App/Execution/TaskExecutor.cs): ejecución asíncrona con aislamiento de errores, reintentos, timeout por intento, cancelación y logging estructurado (`ILogger`). Baseline con los 5 defectos documentados: [`LegacyTaskExecutor.cs`](./TaskFlow.App/Execution/LegacyTaskExecutor.cs). |
| 5 | **Informe de rendimiento** | [`docs/INFORME_RENDIMIENTO.md`](./docs/INFORME_RENDIMIENTO.md): complejidades antes/después y tiempos medidos. |
| 6 | **Reflexión sobre la contribución del LLM** | [`docs/REFLEXION_LLM.md`](./docs/REFLEXION_LLM.md). |

## 📁 Estructura del Subproyecto
```text
07-algorithms/
├── TaskFlow.slnx
├── README.md
├── docs/
│   ├── INFORME_RENDIMIENTO.md          # Entregable 5
│   └── REFLEXION_LLM.md                # Entregable 6
├── TaskFlow.App/
│   ├── DataStructures/
│   │   ├── AvlTree.cs                  # Entregable 1 (optimizado)
│   │   └── UnbalancedBst.cs            # Baseline
│   ├── Scheduling/
│   │   ├── ScheduledTask.cs            # Modelo de tarea + prioridades
│   │   ├── PriorityTaskQueue.cs        # Entregable 2 (optimizado)
│   │   └── NaiveTaskQueue.cs           # Baseline
│   ├── Sorting/
│   │   └── SortingAlgorithms.cs        # Entregable 3 (Bubble → Merge Sort)
│   ├── Execution/
│   │   ├── TaskExecutor.cs             # Entregable 4 (depurado)
│   │   └── LegacyTaskExecutor.cs       # Baseline con defectos
│   ├── Benchmarks/
│   │   └── PerformanceBenchmark.cs     # Mediciones antes / después
│   └── Program.cs                      # Demo en consola
└── TaskFlow.Tests/
    └── Tests/
        ├── AvlTreeTests.cs             # Invariantes AVL vs SortedDictionary
        ├── PriorityTaskQueueTests.cs   # Orden, estabilidad, casos límite
        ├── SortingTests.cs             # Correctitud, estabilidad, rendimiento
        └── TaskExecutorTests.cs        # Fallos, reintentos, timeout, cancelación, logging
```

## 📊 Resultados Medidos (`Release`, mediana de 7 ejecuciones)

| Área | n | Antes | Después | Mejora |
| :--- | ---: | :--- | :--- | ---: |
| **Árbol** (claves ordenadas, insertar + buscar) | 5 000 | BST: `44,4 ms`, altura 5 000 | AVL: `0,49 ms`, altura 13 | **~92x** |
| **Cola de prioridad** (encolar + desencolar) | 5 000 | List + Sort: `1 637 ms` | Montículo: `0,41 ms` | **~3 950x** |
| **Ordenamiento** (enteros aleatorios) | 20 000 | Bubble Sort: `576 ms` | Merge Sort: `1,20 ms` | **~480x** |
| **Ejecución de tareas** | 6 | Excepción en la 1.ª iteración | 4 OK, 1 fallida, 1 timeout, sin caídas | Estable |

Detalle, complejidades y análisis (incluido el caso en que el AVL es más lento) en el [informe de rendimiento](./docs/INFORME_RENDIMIENTO.md).

## ⚙️ Cómo ejecutar y probar

1. **Demo en consola (árbol, ejecución de tareas con logs y benchmarks):**
   ```bash
   cd 07-algorithms
   dotnet run -c Release --project TaskFlow.App
   ```

2. **Suite de pruebas automatizadas (NUnit, 36 pruebas):**
   ```bash
   cd 07-algorithms
   dotnet test
   ```
