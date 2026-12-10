using TaskFlow.App.Scheduling;

namespace TaskFlow.Tests.Tests;

[TestFixture]
public class PriorityTaskQueueTests
{
    [Test]
    public void Dequeue_ReturnsHighestPriorityFirst_AndFifoForTies()
    {
        var queue = new PriorityTaskQueue();
        queue.Enqueue(ScheduledTask.NoOp("low-1", TaskPriority.Low));
        queue.Enqueue(ScheduledTask.NoOp("high-1", TaskPriority.High));
        queue.Enqueue(ScheduledTask.NoOp("normal-1", TaskPriority.Normal));
        queue.Enqueue(ScheduledTask.NoOp("high-2", TaskPriority.High));
        queue.Enqueue(ScheduledTask.NoOp("critical-1", TaskPriority.Critical));
        queue.Enqueue(ScheduledTask.NoOp("high-3", TaskPriority.High));

        Assert.That(Drain(queue), Is.EqualTo(new[] { "critical-1", "high-1", "high-2", "high-3", "normal-1", "low-1" }));
    }

    [Test]
    public void LargeInput_IsStableAndMatchesStableSortReference()
    {
        var random = new Random(3);
        var tasks = Enumerable.Range(0, 5_000)
            .Select(i => ScheduledTask.NoOp($"T{i}", (TaskPriority)random.Next(0, 4)))
            .ToList();

        var expected = tasks
            .OrderByDescending(t => t.Priority) // OrderBy de LINQ es estable
            .Select(t => t.Id);

        var queue = new PriorityTaskQueue();
        foreach (var t in tasks) queue.Enqueue(t);

        Assert.That(Drain(queue), Is.EqualTo(expected));
    }

    [Test]
    public void EnqueueRange_MixedWithEnqueue_PreservesArrivalOrderForTies()
    {
        var queue = new PriorityTaskQueue(initialCapacity: 0);
        queue.Enqueue(ScheduledTask.NoOp("a", TaskPriority.Normal));
        queue.EnqueueRange([
            ScheduledTask.NoOp("b", TaskPriority.Normal),
            ScheduledTask.NoOp("c", TaskPriority.Critical),
            ScheduledTask.NoOp("d", TaskPriority.Normal)
        ]);
        queue.Enqueue(ScheduledTask.NoOp("e", TaskPriority.Critical));

        Assert.That(Drain(queue), Is.EqualTo(new[] { "c", "e", "a", "b", "d" }));
    }

    [Test]
    public void NaiveQueue_IsNotStable_ForEqualPriorities()
    {
        // Evidencia del defecto del baseline: List.Sort (introsort) no garantiza el orden FIFO.
        var naive = new NaiveTaskQueue();
        var ids = Enumerable.Range(0, 200).Select(i => $"T{i}").ToArray();
        foreach (var id in ids) naive.Enqueue(ScheduledTask.NoOp(id, TaskPriority.Normal));

        var output = Enumerable.Range(0, ids.Length).Select(_ => naive.Dequeue().Id).ToArray();

        Assert.That(output, Is.Not.EqualTo(ids));
    }

    [Test]
    public void EmptyQueue_TryMethodsReturnFalse_AndDequeueThrowsClearError()
    {
        var queue = new PriorityTaskQueue();

        Assert.Multiple(() =>
        {
            Assert.That(queue.TryPeek(out _), Is.False);
            Assert.That(queue.TryDequeue(out _), Is.False);
            Assert.That(() => queue.Dequeue(), Throws.InvalidOperationException);
            Assert.That(() => queue.Enqueue(null!), Throws.ArgumentNullException);
        });
    }

    [Test]
    public void ScheduledTask_RejectsInvalidArguments()
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => new ScheduledTask("", "x", TaskPriority.Low, _ => Task.CompletedTask), Throws.ArgumentException);
            Assert.That(() => new ScheduledTask("id", "x", TaskPriority.Low, null!), Throws.ArgumentNullException);
            Assert.That(() => new ScheduledTask("id", "x", (TaskPriority)99, _ => Task.CompletedTask), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    private static List<string> Drain(PriorityTaskQueue queue)
    {
        var ids = new List<string>();
        while (queue.TryDequeue(out var task)) ids.Add(task.Id);
        return ids;
    }
}
