using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TaskFlow.App.Scheduling;

namespace TaskFlow.App.Execution;

public enum TaskOutcome
{
    Succeeded,
    Failed,
    TimedOut,
    Cancelled
}

public sealed record TaskExecutionResult(
    string TaskId,
    string TaskName,
    TaskPriority Priority,
    TaskOutcome Outcome,
    int Attempts,
    TimeSpan Duration,
    string? Error = null);

public sealed record ExecutionReport(IReadOnlyList<TaskExecutionResult> Results)
{
    public int Succeeded => Results.Count(r => r.Outcome == TaskOutcome.Succeeded);
    public int Failed => Results.Count(r => r.Outcome == TaskOutcome.Failed);
    public int TimedOut => Results.Count(r => r.Outcome == TaskOutcome.TimedOut);
    public int Cancelled => Results.Count(r => r.Outcome == TaskOutcome.Cancelled);
}

public sealed record TaskExecutorOptions
{
    /// <summary>Tiempo máximo por intento.</summary>
    public TimeSpan TaskTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Reintentos adicionales tras el primer intento fallido (0 = sin reintentos).</summary>
    public int MaxRetries { get; init; } = 2;

    /// <summary>Espera base entre reintentos; crece linealmente (base × intento).</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(100);
}

/// <summary>
/// Ejecutor de tareas depurado — Entregable 4. Corrige los defectos de <see cref="LegacyTaskExecutor"/>:
/// <list type="bullet">
/// <item>Consume una <see cref="PriorityTaskQueue"/> con <c>TryDequeue</c> (sin modificar colecciones mientras se recorren).</item>
/// <item>Totalmente asíncrono (<c>await</c>), sin <c>.Wait()</c> ni bloqueos.</item>
/// <item>Aísla los errores: cada tarea se ejecuta en su propio try/catch y un fallo no detiene a las demás.</item>
/// <item>Tiempo de espera por intento y reintentos con espera incremental.</item>
/// <item>Respeta la cancelación externa: las tareas pendientes se reportan como <see cref="TaskOutcome.Cancelled"/>.</item>
/// <item>Logging estructurado con <see cref="ILogger"/> y un <see cref="ExecutionReport"/> con el resultado de cada tarea.</item>
/// </list>
/// </summary>
public sealed partial class TaskExecutor
{
    private readonly ILogger<TaskExecutor> _logger;
    private readonly TaskExecutorOptions _options;

    public TaskExecutor(ILogger<TaskExecutor> logger, TaskExecutorOptions? options = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options ?? new TaskExecutorOptions();

        if (_options.TaskTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "TaskTimeout debe ser mayor que cero.");
        }

        if (_options.MaxRetries < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxRetries no puede ser negativo.");
        }

        if (_options.RetryDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "RetryDelay no puede ser negativo.");
        }
    }

    public async Task<ExecutionReport> RunAllAsync(PriorityTaskQueue queue, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queue);

        LogRunStarted(queue.Count);
        var results = new List<TaskExecutionResult>(queue.Count);

        while (queue.TryDequeue(out var task))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                LogTaskSkipped(task.Id, task.Name);
                results.Add(new TaskExecutionResult(task.Id, task.Name, task.Priority, TaskOutcome.Cancelled, 0, TimeSpan.Zero, "Ejecución cancelada antes de iniciar la tarea."));
                continue;
            }

            results.Add(await ExecuteWithRetriesAsync(task, cancellationToken).ConfigureAwait(false));
        }

        var report = new ExecutionReport(results);
        LogRunFinished(results.Count, report.Succeeded, report.Failed, report.TimedOut, report.Cancelled);
        return report;
    }

    private async Task<TaskExecutionResult> ExecuteWithRetriesAsync(ScheduledTask task, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var maxAttempts = _options.MaxRetries + 1;
        var outcome = TaskOutcome.Failed;
        string? lastError = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptCts.CancelAfter(_options.TaskTimeout);

            try
            {
                LogAttemptStarted(task.Id, task.Name, task.Priority, attempt, maxAttempts);

                // WaitAsync garantiza el timeout aunque la tarea ignore el token.
                await task.Work(attemptCts.Token).WaitAsync(attemptCts.Token).ConfigureAwait(false);

                LogTaskSucceeded(task.Id, attempt, stopwatch.Elapsed.TotalMilliseconds);
                return Result(task, TaskOutcome.Succeeded, attempt, stopwatch.Elapsed);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                LogTaskCancelled(task.Id, attempt);
                return Result(task, TaskOutcome.Cancelled, attempt, stopwatch.Elapsed, "Cancelada por el solicitante.");
            }
            catch (OperationCanceledException) when (attemptCts.IsCancellationRequested)
            {
                outcome = TaskOutcome.TimedOut;
                lastError = $"Superó el tiempo máximo de {_options.TaskTimeout.TotalMilliseconds:F0} ms.";
                LogAttemptTimedOut(task.Id, attempt, _options.TaskTimeout.TotalMilliseconds);
            }
            catch (Exception ex)
            {
                outcome = TaskOutcome.Failed;
                lastError = $"{ex.GetType().Name}: {ex.Message}";
                LogAttemptFailed(ex, task.Id, attempt);
            }

            if (attempt < maxAttempts && _options.RetryDelay > TimeSpan.Zero)
            {
                try
                {
                    await Task.Delay(_options.RetryDelay * attempt, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    LogTaskCancelled(task.Id, attempt);
                    return Result(task, TaskOutcome.Cancelled, attempt, stopwatch.Elapsed, "Cancelada durante la espera de reintento.");
                }
            }
        }

        LogTaskGaveUp(task.Id, maxAttempts, outcome, lastError);
        return Result(task, outcome, maxAttempts, stopwatch.Elapsed, lastError);
    }

    private static TaskExecutionResult Result(ScheduledTask task, TaskOutcome outcome, int attempts, TimeSpan duration, string? error = null) =>
        new(task.Id, task.Name, task.Priority, outcome, attempts, duration, error);

    [LoggerMessage(Level = LogLevel.Information, Message = "Iniciando ejecución de {TaskCount} tareas")]
    private partial void LogRunStarted(int taskCount);

    [LoggerMessage(Level = LogLevel.Debug, Message = "[{TaskId}] {TaskName} ({Priority}) intento {Attempt}/{MaxAttempts}")]
    private partial void LogAttemptStarted(string taskId, string taskName, TaskPriority priority, int attempt, int maxAttempts);

    [LoggerMessage(Level = LogLevel.Information, Message = "[{TaskId}] completada en el intento {Attempt} ({ElapsedMs:F1} ms)")]
    private partial void LogTaskSucceeded(string taskId, int attempt, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "[{TaskId}] intento {Attempt} falló")]
    private partial void LogAttemptFailed(Exception exception, string taskId, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "[{TaskId}] intento {Attempt} superó el tiempo máximo de {TimeoutMs} ms")]
    private partial void LogAttemptTimedOut(string taskId, int attempt, double timeoutMs);

    [LoggerMessage(Level = LogLevel.Error, Message = "[{TaskId}] abandonada tras {Attempts} intentos: {Outcome} — {Error}")]
    private partial void LogTaskGaveUp(string taskId, int attempts, TaskOutcome outcome, string? error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "[{TaskId}] cancelada en el intento {Attempt}")]
    private partial void LogTaskCancelled(string taskId, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "[{TaskId}] {TaskName} omitida: la ejecución fue cancelada")]
    private partial void LogTaskSkipped(string taskId, string taskName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Ejecución finalizada: {Total} tareas | OK {Succeeded} | Fallidas {Failed} | Timeout {TimedOut} | Canceladas {Cancelled}")]
    private partial void LogRunFinished(int total, int succeeded, int failed, int timedOut, int cancelled);
}
