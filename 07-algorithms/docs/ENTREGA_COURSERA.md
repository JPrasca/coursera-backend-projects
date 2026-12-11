# Textos para el formulario de entrega (Coursera)

> Copiar cada sección en su campo (texto plano: el editor de Coursera no interpreta Markdown). Los enlaces funcionan cuando el commit esté publicado en GitHub (`git push`).
> Repositorio: https://github.com/JPrasca/coursera-backend-projects/tree/main/07-algorithms

---

## Título del proyecto

TaskFlow: programador de tareas optimizado con árbol AVL, cola de prioridad con montículo binario y Merge Sort (.NET 10)

---

## 1. Implementación optimizada del árbol binario

Reemplacé el árbol binario de búsqueda sin balancear por un árbol AVL auto-balanceado. El BST original funciona bien con datos aleatorios, pero con claves ordenadas (IDs autoincrementales o marcas de tiempo, lo habitual en un programador de tareas) degenera en una lista enlazada: con 5 000 claves su altura es 5 000 y cada búsqueda es O(n).

Técnicas de balanceo aplicadas:
- Cada nodo guarda su altura, así el factor de balance se calcula en O(1).
- Tras cada inserción o eliminación se rebalancea con rotaciones simples (casos Izquierda-Izquierda y Derecha-Derecha) o dobles (Izquierda-Derecha y Derecha-Izquierda), manteniendo |altura(izq) − altura(der)| ≤ 1.
- La búsqueda es iterativa (sin recursión ni asignaciones) y hay consulta por rango con poda de subárboles en O(log n + k).

Resultado: búsqueda, inserción y eliminación O(log n) garantizadas. Con 5 000 claves ordenadas la altura baja de 5 000 a 13 y la carga + búsqueda pasa de 44,4 ms a 0,49 ms (~92x).

Código completo: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/TaskFlow.App/DataStructures/AvlTree.cs
Versión original para comparar: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/TaskFlow.App/DataStructures/UnbalancedBst.cs

---

## 2. Algoritmo optimizado de programación de tareas

La cola original guardaba las tareas en una List y la re-ordenaba completa en cada inserción (O(n log n) por llamada) y desencolaba con RemoveAt(0) (O(n)). Procesar n tareas costaba O(n² log n). Además List.Sort no es estable, así que tareas con la misma prioridad podían ejecutarse fuera de su orden de llegada.

La versión optimizada es una cola de prioridad con montículo binario sobre un arreglo:
- Enqueue y Dequeue en O(log n) (sift-up / sift-down); Peek en O(1).
- EnqueueRange usa el heapify de Floyd: carga masiva en O(n) en vez de O(n log n).
- Orden mejorado: mayor prioridad primero y, a igual prioridad, FIFO gracias a un número de secuencia monotónico. La ejecución es estable y determinista.
- Desplaza elementos en lugar de intercambiarlos (menos escrituras) y libera referencias al desencolar.

Resultado con 5 000 tareas (encolar + desencolar todas): de 1 637 ms a 0,41 ms (~3 950x).

Código completo: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/TaskFlow.App/Scheduling/PriorityTaskQueue.cs

---

## 3. Algoritmo de ordenamiento optimizado

Partí de un Bubble Sort O(n²) y lo reemplacé por un Merge Sort híbrido O(n log n) con cuatro mejoras:
1. Un único búfer auxiliar de n/2 elementos reservado una sola vez (no se asigna memoria en cada mezcla).
2. Insertion Sort para subarreglos de hasta 16 elementos, donde es más rápido que seguir dividiendo.
3. Si las dos mitades ya están en orden se omite la mezcla, así que datos casi ordenados se procesan en ~O(n).
4. Es estable: elementos iguales mantienen su orden relativo, lo que importa al ordenar tareas por prioridad.

Resultado con 20 000 enteros aleatorios: de 576 ms a 1,20 ms (~480x). La mejora crece con n: al cuadruplicar los datos Bubble Sort tarda ~36x más y Merge Sort ~5x.

Código completo: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/TaskFlow.App/Sorting/SortingAlgorithms.cs

---

## 4. Código depurado de ejecución de tareas

El ejecutor original tenía cinco defectos:
1. Eliminaba elementos de la lista dentro del foreach, lo que lanza InvalidOperationException.
2. Usaba .Wait(), que bloquea el hilo y envuelve los errores en AggregateException.
3. No tenía try/catch: una tarea fallida abortaba todas las siguientes.
4. No tenía tiempo de espera: una tarea colgada bloqueaba el ejecutor para siempre.
5. No validaba entradas y escribía con Console.WriteLine en lugar de usar logging.

La versión depurada:
- Consume la cola de prioridad con TryDequeue, sin modificar colecciones mientras se recorren.
- Es totalmente asíncrona (async/await).
- Aísla cada tarea en su propio try/catch y la reintenta con espera incremental.
- Aplica un timeout por intento con CancellationTokenSource + WaitAsync, que funciona incluso si la tarea ignora el token.
- Respeta la cancelación externa y marca las tareas pendientes como canceladas.
- Registra con logging estructurado (ILogger + LoggerMessage) y devuelve un informe con el resultado, los intentos, la duración y el error de cada tarea.

En la demo, 6 tareas (una con fallo transitorio, una con fallo permanente y una colgada) terminan con 4 OK, 1 fallida y 1 por timeout, sin detener el proceso.

Código depurado: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/TaskFlow.App/Execution/TaskExecutor.cs
Código original con los defectos documentados: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/TaskFlow.App/Execution/LegacyTaskExecutor.cs

---

## 5. Informe de resultados y código anotado

Resumen antes / después:
- Árbol binario (búsqueda/inserción): O(n) peor caso → O(log n) garantizado. Medido: 44,4 → 0,49 ms (5 000 claves ordenadas). Mejora: ~92x.
- Cola de tareas (procesar n): O(n² log n) → O(n log n). Medido: 1 637 → 0,41 ms (5 000 tareas). Mejora: ~3 950x.
- Ordenamiento: O(n²) → O(n log n). Medido: 576 → 1,20 ms (20 000 enteros). Mejora: ~480x.
- Ejecución de tareas: Excepción en la 1.ª iteración → Aislamiento de fallos, reintentos, timeout. Medido: 6 tareas: 4 OK, 1 fallida, 1 timeout. Mejora: Estable.

Método: build Release de .NET 10, Stopwatch, mediana de 7 ejecuciones tras un calentamiento de ≥ 300 ms para que el JIT optimice ambas versiones por igual.

Un resultado negativo que también reporto: con claves aleatorias el AVL es ~0,8x (algo más lento) que el BST, porque el BST ya queda casi balanceado (altura 27) y el AVL paga el costo de rotar. Se acepta ese costo a cambio del comportamiento garantizado en el peor caso.

La corrección se verifica con 36 pruebas NUnit: invariantes del AVL tras 20 000 operaciones aleatorias, orden estable de la cola frente a una referencia, Merge Sort contra Array.Sort en casos límite, y fallos, reintentos, timeout y cancelación del ejecutor.

Todo el código está anotado con comentarios XML que explican la complejidad y el motivo de cada optimización.

Informe completo: https://github.com/JPrasca/coursera-backend-projects/blob/main/07-algorithms/docs/INFORME_RENDIMIENTO.md
Proyecto y pruebas: https://github.com/JPrasca/coursera-backend-projects/tree/main/07-algorithms

---

## 6. Reflexión sobre la contribución del LLM

> ⚠️ PERSONALIZAR antes de enviar: nombrar la herramienta que usaste (Microsoft Copilot en las actividades, otro asistente para este proyecto, etc.) y ajustar los ejemplos a tu experiencia real.

[Herramienta] me ayudó en cada paso:
- Árbol binario: generó un BST funcional y, al pedirle optimizarlo, propuso el AVL con las cuatro rotaciones y alturas cacheadas. Para no confiar en que "parecía correcto" agregué una validación de invariantes y pruebas contra SortedDictionary.
- Cola de prioridad: identificó que re-ordenar la lista en cada inserción era O(n² log n) y propuso el montículo binario. El desempate FIFO por número de secuencia salió de revisar por qué tareas con igual prioridad cambiaban de orden.
- Ordenamiento: explicó por qué Bubble Sort es cuadrático y sugirió mejoras concretas al Merge Sort (búfer único, insertion sort para tramos pequeños, omitir mezclas ya ordenadas).
- Depuración: detectó los defectos del ejecutor original (modificar la lista en el foreach, .Wait(), falta de try/catch y de timeout) y propuso la versión asíncrona con reintentos, cancelación y logging.
- Informe: ayudó con la tabla de complejidades y el código de medición. Las primeras mediciones eran engañosas por el JIT escalonado de .NET y hubo que corregir el calentamiento.

Conclusión: el LLM aporta mucho en la primera versión y en reconocer patrones ineficientes conocidos, pero los defectos sutiles (estabilidad, casos límite, mediciones sesgadas) solo aparecieron al escribir pruebas y medir. Las pruebas automatizadas fueron mi filtro para aceptar o rechazar cada sugerencia.
