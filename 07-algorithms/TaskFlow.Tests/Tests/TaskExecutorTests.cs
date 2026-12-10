using Microsoft.Extensions.Logging;
using TaskFlow.App.Execution;
using TaskFlow.App.Scheduling;

namespace TaskFlow.Tests.Tests;

[TestFixture]
public class TaskExecutorTests
{
    private ListLogger<TaskExecutor> _logger = null!;

    private static readonly TaskExecutorOptions FastOptions = new()
    {
        TaskTimeout = TimeSpan.FromMilliseconds(200),
        MaxRetries = 2,
        RetryDelay = TimeSpan.Zero
    };

    [SetUp]
    public void SetUp() => _logger = new ListLogger<TaskExecutor>();

    [Test]
    public void Legacy_ModifyingListDuringIteration_Throws()
    {
        var tasks = new List<ScheduledTask> { ScheduledTask.NoOp("a", TaskPriority.Low), ScheduledTask.NoOp("b", TaskPriority.High) };

        Assert.That(() => new LegacyTaskExecutor().RunAll(tasks), Throws.InvalidOperationException);
    }

    [Test]
    public void Legacy_SingleFailure_AbortsRemainingTasks()
    {
        var legacy = new LegacyTaskExecutor();
        var tasks = new List<ScheduledTask>
        {
            new("boom", "Falla", TaskPriority.Critical, _ => throw new InvalidOperationException("boom")),
            ScheduledTask.NoOp("ok", TaskPriority.Low)
        };

        Assert.Multiple(() =>
        {
            Assert.That(() => legacy.RunAll(tasks), Throws.InvalidOperationException.With.Message.EqualTo("boom"));
            Assert.That(legacy.ExecutedCount, Is.Zero);
        });
    }

    [Test]
    public async Task RunAll_ExecutesInPriorityOrder_AndReportsSuccess()
    {
        var executed = new List<string>();
        var queue = new PriorityTaskQueue();
        foreach (var (id, priority) in new[] { ("low", TaskPriority.Low), ("crit", TaskPriority.Critical), ("norm", TaskPriority.Normal) })
        {
            queue.Enqueue(new ScheduledTask(id, id, priority, _ => { executed.Add(id); return Task.CompletedTask; }));
        }

        var report = await new TaskExecutor(_logger, FastOptions).RunAllAsync(queue);

        Assert.Multiple(() =>
        {
            Assert.That(executed, Is.EqualTo(new[] { "crit", "norm", "low" }));
            Assert.That(report.Succeeded, Is.EqualTo(3));
            Assert.That(queue.Count, Is.Zero);
        });
    }

    [Test]
    public async Task FailingTask_DoesNotStopOthers_AndIsRetriedThenReported()
    {
        var attempts = 0;
        var queue = new PriorityTaskQueue();
        queue.Enqueue(new ScheduledTask("bad", "Siempre falla", TaskPriority.Critical, _ => { attempts++; throw new IOException("disco lleno"); }));
        queue.Enqueue(ScheduledTask.NoOp("good", TaskPriority.Low));

        var report = await new TaskExecutor(_logger, FastOptions).RunAllAsync(queue);
        var bad = report.Results.Single(r => r.TaskId == "bad");

        Assert.Multiple(() =>
        {
            Assert.That(attempts, Is.EqualTo(3), "1 intento + 2 reintentos");
            Assert.That(bad.Outcome, Is.EqualTo(TaskOutcome.Failed));
            Assert.That(bad.Error, Does.Contain("IOException").And.Contain("disco lleno"));
            Assert.That(report.Results.Single(r => r.TaskId == "good").Outcome, Is.EqualTo(TaskOutcome.Succeeded));
            Assert.That(_logger.Entries.Count(e => e.Level == LogLevel.Warning && e.Exception is IOException), Is.EqualTo(3));
            Assert.That(_logger.Entries.Any(e => e.Level == LogLevel.Error && e.Message.Contains("bad")), Is.True);
        });
    }

    [Test]
    public async Task TransientFailure_SucceedsOnRetry()
    {
        var attempts = 0;
        var queue = new PriorityTaskQueue();
        queue.Enqueue(new ScheduledTask("flaky", "Intermitente", TaskPriority.High,
            _ => ++attempts < 2 ? throw new TimeoutException("transitorio") : Task.CompletedTask));

        var report = await new TaskExecutor(_logger, FastOptions).RunAllAsync(queue);

        Assert.Multiple(() =>
        {
            Assert.That(report.Results[0].Outcome, Is.EqualTo(TaskOutcome.Succeeded));
            Assert.That(report.Results[0].Attempts, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task HangingTask_ThatIgnoresToken_TimesOutInsteadOfBlocking()
    {
        var never = new TaskCompletionSource();
        var queue = new PriorityTaskQueue();
        queue.Enqueue(new ScheduledTask("hang", "Colgada", TaskPriority.High, _ => never.Task));
        queue.Enqueue(ScheduledTask.NoOp("next", TaskPriority.Low));

        var options = FastOptions with { MaxRetries = 0, TaskTimeout = TimeSpan.FromMilliseconds(100) };
        var report = await new TaskExecutor(_logger, options).RunAllAsync(queue).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(report.Results[0].Outcome, Is.EqualTo(TaskOutcome.TimedOut));
            Assert.That(report.Results[1].Outcome, Is.EqualTo(TaskOutcome.Succeeded));
        });
    }

    [Test]
    public async Task ExternalCancellation_StopsCurrentTask_AndMarksPendingAsCancelled()
    {
        using var cts = new CancellationTokenSource();
        var queue = new PriorityTaskQueue();
        queue.Enqueue(new ScheduledTask("first", "Cancela la ejecución", TaskPriority.Critical, async ct =>
        {
            cts.Cancel();
            await Task.Delay(Timeout.Infinite, ct);
        }));
        queue.Enqueue(ScheduledTask.NoOp("pending-1", TaskPriority.Normal));
        queue.Enqueue(ScheduledTask.NoOp("pending-2", TaskPriority.Low));

        var report = await new TaskExecutor(_logger, FastOptions with { TaskTimeout = TimeSpan.FromSeconds(10) }).RunAllAsync(queue, cts.Token);

        Assert.Multiple(() =>
        {
            Assert.That(report.Cancelled, Is.EqualTo(3));
            Assert.That(report.Results.Skip(1).All(r => r.Attempts == 0), Is.True);
        });
    }

    [Test]
    public void InvalidArguments_AreRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => new TaskExecutor(null!), Throws.ArgumentNullException);
            Assert.That(() => new TaskExecutor(_logger, new TaskExecutorOptions { TaskTimeout = TimeSpan.Zero }), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new TaskExecutor(_logger, new TaskExecutorOptions { MaxRetries = -1 }), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(async () => await new TaskExecutor(_logger).RunAllAsync(null!), Throws.ArgumentNullException);
        });
    }
}

/// <summary>Logger en memoria para verificar el registro estructurado en las pruebas.</summary>
public sealed class ListLogger<T> : ILogger<T>
{
    public sealed record Entry(LogLevel Level, string Message, Exception? Exception);

    public List<Entry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Entries.Add(new Entry(logLevel, formatter(state, exception), exception));
}
