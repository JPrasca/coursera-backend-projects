using TaskFlow.App.Scheduling;

namespace TaskFlow.App.Execution;

/// <summary>
/// Versión original (baseline) del ejecutor de tareas, con los defectos detectados en la depuración:
/// <list type="number">
/// <item>BUG 1: modifica la lista mientras la recorre con <c>foreach</c> → <see cref="InvalidOperationException"/>.</item>
/// <item>BUG 2: <c>.Wait()</c> bloquea el hilo y envuelve los errores en <see cref="AggregateException"/>.</item>
/// <item>BUG 3: una sola tarea que falla aborta todas las siguientes (sin try/catch).</item>
/// <item>BUG 4: sin tiempo de espera: una tarea colgada bloquea el ejecutor indefinidamente.</item>
/// <item>BUG 5: no valida entradas (<c>null</c>) y usa <c>Console.WriteLine</c> en lugar de logging estructurado.</item>
/// </list>
/// Se conserva solo para demostrar los fallos en las pruebas. Usar <see cref="TaskExecutor"/>.
/// </summary>
public sealed class LegacyTaskExecutor
{
    public int ExecutedCount { get; private set; }

    public void RunAll(List<ScheduledTask> tasks)
    {
        tasks.Sort((a, b) => b.Priority.CompareTo(a.Priority));

        foreach (var task in tasks)
        {
            Console.WriteLine("Running " + task.Name);
            task.Work(CancellationToken.None).Wait();
            ExecutedCount++;
            tasks.Remove(task);
        }
    }
}
