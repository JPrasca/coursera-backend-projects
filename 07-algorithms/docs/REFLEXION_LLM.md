# Reflexión sobre la contribución del LLM

Entregable 6. Resumen de cómo el asistente LLM ayudó en cada paso del proyecto y dónde fue necesario el criterio propio.

## Paso a paso

| Paso | Cómo ayudó el LLM | Qué hubo que revisar o corregir |
| :--- | :--- | :--- |
| **1. Árbol binario** | Generó rápidamente un BST funcional y, al pedirle optimizarlo, propuso un AVL con las cuatro rotaciones (II, DD, ID, DI), alturas cacheadas por nodo y búsqueda iterativa. También sugirió la consulta por rango con poda. | El BST inicial degeneraba con claves ordenadas (altura = n). Se exigió un método `ValidateInvariants()` y pruebas contra `SortedDictionary` para no confiar solo en que "parecía correcto". |
| **2. Cola de prioridad** | Identificó que re-ordenar la lista en cada `Enqueue` y usar `RemoveAt(0)` daba O(n² log n) y propuso un montículo binario con sift-up/sift-down y heapify de Floyd para cargas masivas. | La primera versión del baseline no respetaba el orden de llegada en empates (`List.Sort` no es estable). Se añadió un número de secuencia como desempate para que la ejecución fuera determinista. |
| **3. Ordenamiento** | Explicó por qué Bubble Sort es O(n²) y generó un Merge Sort; luego sugirió mejoras concretas: búfer único, insertion sort bajo 16 elementos y omitir la mezcla cuando las mitades ya están en orden. | Se verificó la estabilidad (necesaria al ordenar tareas por prioridad) y los casos límite con pruebas parametrizadas frente a `Array.Sort`. |
| **4. Depuración del ejecutor** | Detectó los defectos del código original: modificar la lista dentro del `foreach`, `.Wait()` bloqueante, ausencia de try/catch, sin timeout. Propuso el ejecutor asíncrono con reintentos, `CancellationToken`, `WaitAsync` para tareas que ignoran el token y logging estructurado con `LoggerMessage`. | Se diferenció explícitamente cancelación externa de timeout (dos `catch` con filtros `when`) y se comprobó con pruebas que cada caso queda reportado con el resultado correcto. |
| **5. Informe de rendimiento** | Armó la tabla de complejidades y el código de medición con `Stopwatch`. | Las primeras mediciones eran engañosas: el JIT escalonado dejaba código sin optimizar en las corridas cortas, y desactivarlo inflaba el baseline al perder PGO. Se resolvió con un calentamiento por tiempo. También se reportó con honestidad el único caso en que el AVL es más lento (claves aleatorias). |

## Conclusiones

- **Dónde aporta más:** en la primera versión funcional, en reconocer patrones ineficientes conocidos (N², recorridos que mutan colecciones, E/S bloqueante) y en proponer la estructura de datos adecuada con su complejidad.
- **Dónde no basta:** el código generado "compila y parece correcto", pero los defectos sutiles (estabilidad, casos límite, mediciones sesgadas por el JIT) solo aparecieron al escribir pruebas y medir. Las pruebas automatizadas fueron el filtro principal para aceptar o rechazar sus sugerencias.
- **Forma de trabajo que funcionó:** pedir primero la versión simple, medirla, pedir la optimización explicando el cuello de botella concreto y validar cada cambio con pruebas antes de aceptarlo.
