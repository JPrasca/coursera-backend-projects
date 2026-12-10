using System.Diagnostics.CodeAnalysis;

namespace TaskFlow.App.Scheduling;

/// <summary>
/// Cola de prioridad optimizada para la programación de tareas — Entregable 2.
/// Implementada como montículo binario (binary heap) sobre un arreglo:
/// <list type="bullet">
/// <item><c>Enqueue</c> / <c>Dequeue</c>: O(log n) (sift-up / sift-down).</item>
/// <item><c>Peek</c>: O(1).</item>
/// <item><c>EnqueueRange</c>: O(n + m) mediante heapify de Floyd en lugar de m inserciones O(log n).</item>
/// </list>
/// Orden: mayor <see cref="TaskPriority"/> primero; a igual prioridad se respeta el orden de llegada (FIFO)
/// usando un número de secuencia monotónico, lo que hace la cola estable y determinista.
/// No es segura para múltiples hilos: el consumidor (<c>TaskExecutor</c>) es único.
/// </summary>
public sealed class PriorityTaskQueue
{
    private readonly record struct Entry(ScheduledTask Task, long Sequence);

    private Entry[] _heap;
    private int _count;
    private long _nextSequence;

    public PriorityTaskQueue(int initialCapacity = 16)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);
        _heap = new Entry[Math.Max(initialCapacity, 4)];
    }

    public int Count => _count;

    public void Enqueue(ScheduledTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        EnsureCapacity(_count + 1);
        _heap[_count] = new Entry(task, _nextSequence++);
        SiftUp(_count);
        _count++;
    }

    public void EnqueueRange(IEnumerable<ScheduledTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var items = tasks as IReadOnlyCollection<ScheduledTask> ?? tasks.ToList();
        if (items.Count == 0)
        {
            return;
        }

        EnsureCapacity(_count + items.Count);
        foreach (var task in items)
        {
            ArgumentNullException.ThrowIfNull(task);
            _heap[_count++] = new Entry(task, _nextSequence++);
        }

        // Heapify de Floyd: O(n) en vez de O(m log n).
        for (var i = (_count / 2) - 1; i >= 0; i--)
        {
            SiftDown(i);
        }
    }

    public ScheduledTask Dequeue() =>
        TryDequeue(out var task) ? task : throw new InvalidOperationException("La cola de tareas está vacía.");

    public bool TryDequeue([MaybeNullWhen(false)] out ScheduledTask task)
    {
        if (_count == 0)
        {
            task = null;
            return false;
        }

        task = _heap[0].Task;
        _count--;
        _heap[0] = _heap[_count];
        _heap[_count] = default; // libera la referencia para el GC
        if (_count > 0)
        {
            SiftDown(0);
        }

        return true;
    }

    public bool TryPeek([MaybeNullWhen(false)] out ScheduledTask task)
    {
        task = _count > 0 ? _heap[0].Task : null;
        return task is not null;
    }

    public void Clear()
    {
        Array.Clear(_heap, 0, _count);
        _count = 0;
    }

    private static bool Precedes(in Entry a, in Entry b) =>
        a.Task.Priority != b.Task.Priority
            ? a.Task.Priority > b.Task.Priority
            : a.Sequence < b.Sequence;

    private void SiftUp(int index)
    {
        var item = _heap[index];
        while (index > 0)
        {
            var parent = (index - 1) >> 1;
            if (!Precedes(item, _heap[parent]))
            {
                break;
            }

            _heap[index] = _heap[parent]; // desplaza en vez de intercambiar: menos escrituras
            index = parent;
        }

        _heap[index] = item;
    }

    private void SiftDown(int index)
    {
        var item = _heap[index];
        var half = _count >> 1;
        while (index < half)
        {
            var child = (index << 1) + 1;
            var right = child + 1;
            if (right < _count && Precedes(_heap[right], _heap[child]))
            {
                child = right;
            }

            if (!Precedes(_heap[child], item))
            {
                break;
            }

            _heap[index] = _heap[child];
            index = child;
        }

        _heap[index] = item;
    }

    private void EnsureCapacity(int required)
    {
        if (required > _heap.Length)
        {
            Array.Resize(ref _heap, Math.Max(required, _heap.Length * 2));
        }
    }
}
