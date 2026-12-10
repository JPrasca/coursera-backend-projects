namespace TaskFlow.App.Scheduling;

public enum TaskPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Critical = 3
}

/// <summary>
/// Tarea programable. El trabajo recibe un <see cref="CancellationToken"/> para poder
/// cancelarse por tiempo de espera o por cancelación externa.
/// </summary>
public sealed class ScheduledTask
{
    public ScheduledTask(string id, string name, TaskPriority priority, Func<CancellationToken, Task> work)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(work);
        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentOutOfRangeException(nameof(priority), priority, "Prioridad no válida.");
        }

        Id = id;
        Name = name;
        Priority = priority;
        Work = work;
    }

    public string Id { get; }
    public string Name { get; }
    public TaskPriority Priority { get; }
    public Func<CancellationToken, Task> Work { get; }

    /// <summary>Atajo para tareas sin trabajo real (pruebas y benchmarks).</summary>
    public static ScheduledTask NoOp(string id, TaskPriority priority) =>
        new(id, $"Tarea {id}", priority, _ => Task.CompletedTask);

    public override string ToString() => $"{Id} ({Priority})";
}
