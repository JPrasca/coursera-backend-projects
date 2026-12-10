# Informe de rendimiento — TaskFlow

Entregable 5 del proyecto final del curso **Estructuras de datos y algoritmos** (Coursera / Microsoft).
Compara la complejidad temporal y el tiempo medido **antes** (versión original generada en la primera iteración) y **después** de la optimización de cada componente.

## 1. Resumen de complejidades

| Componente | Operación | Antes | Después |
| :--- | :--- | :--- | :--- |
| **Árbol binario** (`UnbalancedBst` → `AvlTree`) | Búsqueda | O(log n) promedio, **O(n)** peor caso | **O(log n)** garantizado |
| | Inserción / eliminación | O(log n) promedio, **O(n)** peor caso | **O(log n)** garantizado |
| | Consulta por rango | — | O(log n + k) |
| | Altura con n claves ordenadas | n | ≤ 1,44·log₂(n) |
| **Cola de tareas** (`NaiveTaskQueue` → `PriorityTaskQueue`) | Encolar | O(n log n) (re-ordena toda la lista) | **O(log n)** (sift-up) |
| | Desencolar | O(n) (`RemoveAt(0)`) | **O(log n)** (sift-down) |
| | Consultar siguiente | O(1) | O(1) |
| | Carga masiva de m tareas | O(m · n log n) | **O(n + m)** (heapify de Floyd) |
| | Procesar n tareas completas | **O(n² log n)** | **O(n log n)** |
| | Orden ante empates | No estable (introsort) | Estable (FIFO por secuencia) |
| **Ordenamiento** (`BubbleSort` → `MergeSort`) | Peor caso | **O(n²)** | **O(n log n)** |
| | Mejor caso (ya ordenado) | O(n²) (sin salida anticipada) | ~O(n) (omite mezclas ordenadas) |
| | Memoria auxiliar | O(1) | O(n/2), un solo búfer |
| | Estable | Sí | Sí |
| **Ejecutor de tareas** (`LegacyTaskExecutor` → `TaskExecutor`) | Recorrido de la cola | Falla (`InvalidOperationException`) | O(n log n) con `TryDequeue` |
| | Tarea que falla | Aborta todas las siguientes | Aislada, reintentos con espera incremental |
| | Tarea colgada | Bloqueo indefinido | Timeout por intento (`WaitAsync`) |
| | Cancelación / logging | No / `Console.WriteLine` | `CancellationToken` / `ILogger` estructurado |

## 2. Resultados medidos

**Entorno:** .NET 10, build `Release`, Intel Core Ultra 7 165H, WSL2 (Linux 6.18).
**Método:** `Stopwatch`, mediana de 7 ejecuciones tras un calentamiento de ≥ 3 ejecuciones y ≥ 300 ms (para que el JIT escalonado llegue a tier-1 con PGO). Datos con semilla fija (`seed = 42`). Los valores varían ±20 % entre corridas; el orden de magnitud es estable.

Reproducir: `dotnet run -c Release --project TaskFlow.App`

| Área | Escenario | n | Antes (ms) | Después (ms) | Mejora |
| :--- | :--- | ---: | ---: | ---: | ---: |
| Árbol binario | Claves **ordenadas**: insertar + buscar todas | 5 000 | 44,419 | 0,485 | **~92x** |
| Árbol binario | Claves **aleatorias**: insertar + buscar todas | 5 000 | 0,747 | 0,934 | 0,8x |
| Cola de prioridad | Encolar n + desencolar n | 1 000 | 52,767 | 0,030 | **~1 780x** |
| Cola de prioridad | Encolar n + desencolar n | 5 000 | 1 637,232 | 0,414 | **~3 950x** |
| Ordenamiento | Enteros aleatorios | 5 000 | 16,108 | 0,232 | **~69x** |
| Ordenamiento | Enteros aleatorios | 20 000 | 575,977 | 1,200 | **~480x** |

Altura del árbol con 5 000 claves: BST ordenado = **5 000**, AVL = **13**; BST aleatorio = 27, AVL = 15.

## 3. Análisis

- **La mejora crece con n**, que es la firma de un cambio de complejidad y no de una micro-optimización: al pasar de 1 000 a 5 000 tareas la cola ingenua tarda ~31x más (O(n² log n)) mientras el montículo tarda ~14x más; al cuadruplicar n en el ordenamiento, Bubble Sort tarda ~36x más (cuadrático + caché) y Merge Sort ~5x (n log n).
- **Árbol AVL con claves aleatorias (0,8x):** cuando los datos ya llegan desordenados, un BST simple queda razonablemente balanceado (altura 27) y el AVL paga el costo de recalcular alturas y rotar. Es el precio de la **garantía**: en el peor caso (claves ordenadas, como IDs autoincrementales o marcas de tiempo, el caso habitual en un programador de tareas) el BST degenera en lista y el AVL es ~90x más rápido. Se prioriza el comportamiento predecible.
- **Ejecutor de tareas:** la mejora no es de velocidad sino de **estabilidad**. En la demo, 6 tareas con un fallo transitorio, un fallo permanente y una tarea colgada terminan con 4 OK, 1 fallida y 1 por timeout, en ~0,9 s y sin detener el proceso; la versión original lanza una excepción en la primera iteración.

## 4. Verificación

`dotnet test` ejecuta 36 pruebas NUnit que comprueban:

- Invariantes del AVL (orden, alturas, factor de balance) tras 20 000 operaciones aleatorias, contra `SortedDictionary` como referencia.
- Orden de la cola idéntico a un ordenamiento estable de LINQ con 5 000 tareas, y que el baseline **no** es estable.
- Merge Sort contra `Array.Sort` en casos límite (vacío, 1 elemento, ordenado, inverso, duplicados, umbral de insertion sort) y estabilidad al ordenar tareas.
- Ejecutor: orden por prioridad, aislamiento de fallos, reintentos, timeout de tareas que ignoran el token, cancelación externa, validación de argumentos y registro en el log; y que el ejecutor original falla.
