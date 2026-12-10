namespace TaskFlow.App.Scheduling;

/// <summary>
/// Versión original (baseline) de la cola de tareas, tal como la generó el LLM en la primera iteración:
/// <list type="bullet">
/// <item><c>Enqueue</c> reordena toda la lista en cada inserción: O(n log n) por llamada → O(n² log n) para n tareas.</item>
/// <item><c>Dequeue</c> usa <c>RemoveAt(0)</c>, que desplaza todos los elementos: O(n).</item>
/// <item><c>List.Sort</c> no es estable: tareas con igual prioridad pueden salir fuera de su orden de llegada.</item>
/// </list>
/// Se conserva solo para el informe de rendimiento y las pruebas comparativas.
/// </summary>
public sealed class NaiveTaskQueue
{
    private readonly List<ScheduledTask> _items = [];

    public int Count => _items.Count;

    public void Enqueue(ScheduledTask task)
    {
        _items.Add(task);
        _items.Sort((a, b) => b.Priority.CompareTo(a.Priority));
    }

    public ScheduledTask Dequeue()
    {
        var task = _items[0];
        _items.RemoveAt(0);
        return task;
    }
}
