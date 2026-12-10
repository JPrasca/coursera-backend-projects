using System.Globalization;
using Microsoft.Extensions.Logging;
using TaskFlow.App.Benchmarks;
using TaskFlow.App.DataStructures;
using TaskFlow.App.Execution;
using TaskFlow.App.Scheduling;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

Console.WriteLine("=== TaskFlow — Optimización de estructuras de datos y algoritmos ===");
Console.WriteLine();

// 1. Árbol AVL: recuperación eficiente por clave y por rango.
var tasksById = new AvlTree<int, string>();
foreach (var id in Enumerable.Range(1, 1_000))
{
    tasksById.AddOrUpdate(id, $"Tarea #{id}");
}

Console.WriteLine("--- [1] Árbol AVL ---");
Console.WriteLine($"Nodos: {tasksById.Count} | Altura: {tasksById.Height} (un BST sin balancear tendría 1000)");
Console.WriteLine($"Rango [500, 504]: {string.Join(", ", tasksById.Range(500, 504).Select(kv => kv.Value))}");
Console.WriteLine();

// 2 y 4. Cola de prioridad + ejecutor depurado con manejo de errores y logging.
Console.WriteLine("--- [2 + 4] Programación y ejecución de tareas ---");
var loggerFactory = LoggerFactory.Create(builder => builder
    .SetMinimumLevel(LogLevel.Information)
    .AddSimpleConsole(o =>
    {
        o.SingleLine = true;
        o.TimestampFormat = "HH:mm:ss.fff ";
    }));

var flakyAttempts = 0;
var queue = new PriorityTaskQueue();
queue.EnqueueRange(
[
    new ScheduledTask("T1", "Generar reporte diario", TaskPriority.Low, ct => Task.Delay(20, ct)),
    new ScheduledTask("T2", "Procesar pagos", TaskPriority.Critical, ct => Task.Delay(30, ct)),
    new ScheduledTask("T3", "Sincronizar inventario (falla 1 vez)", TaskPriority.High, _ =>
        ++flakyAttempts == 1 ? throw new HttpRequestException("Servicio no disponible") : Task.CompletedTask),
    new ScheduledTask("T4", "Enviar notificaciones", TaskPriority.Normal, ct => Task.Delay(10, ct)),
    new ScheduledTask("T5", "Recalcular índices (colgada)", TaskPriority.Normal, ct => Task.Delay(Timeout.Infinite, ct)),
    new ScheduledTask("T6", "Importar archivo corrupto", TaskPriority.High, _ => throw new FormatException("CSV inválido en la línea 42"))
]);

var executor = new TaskExecutor(
    loggerFactory.CreateLogger<TaskExecutor>(),
    new TaskExecutorOptions { TaskTimeout = TimeSpan.FromMilliseconds(300), MaxRetries = 1, RetryDelay = TimeSpan.FromMilliseconds(50) });

var report = await executor.RunAllAsync(queue);
loggerFactory.Dispose(); // vacía el log de consola antes de imprimir la tabla

Console.WriteLine();
Console.WriteLine($"{"Id",-4} {"Prioridad",-9} {"Resultado",-10} {"Intentos",8}  Detalle");
foreach (var r in report.Results)
{
    Console.WriteLine($"{r.TaskId,-4} {r.Priority,-9} {r.Outcome,-10} {r.Attempts,8}  {r.Error}");
}

Console.WriteLine();

// 3 y 5. Benchmarks antes / después.
Console.WriteLine("--- [5] Informe de rendimiento (mediana de 7 ejecuciones) ---");
Console.WriteLine($"{"Área",-18} {"n",7} {"Antes (ms)",12} {"Después (ms)",13} {"Mejora",9}  Escenario");
foreach (var b in PerformanceBenchmark.RunAll())
{
    Console.WriteLine($"{b.Area,-18} {b.Size,7:N0} {b.BaselineMs,12:N3} {b.OptimizedMs,13:N3} {b.Speedup,8:N1}x  {b.Scenario}{(b.Notes is null ? "" : $" ({b.Notes})")}");
}
