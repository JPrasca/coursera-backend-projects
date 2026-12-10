using System.Diagnostics;
using TaskFlow.App.DataStructures;
using TaskFlow.App.Scheduling;
using TaskFlow.App.Sorting;

namespace TaskFlow.App.Benchmarks;

public sealed record BenchmarkResult(
    string Area,
    string Scenario,
    int Size,
    string Baseline,
    double BaselineMs,
    string Optimized,
    double OptimizedMs,
    string? Notes = null)
{
    public double Speedup => OptimizedMs > 0 ? BaselineMs / OptimizedMs : double.PositiveInfinity;
}

/// <summary>
/// Mediciones con <see cref="Stopwatch"/> para el informe de rendimiento — Entregable 5.
/// Cada medición se repite 7 veces y se toma la mediana tras un calentamiento de al menos 3 ejecuciones y 300 ms (JIT escalonado + PGO).
/// Son indicativas (no sustituyen a BenchmarkDotNet), pero suficientes para evidenciar el cambio de complejidad.
/// </summary>
public static class PerformanceBenchmark
{
    private const int Repetitions = 7;
    private const int WarmupRuns = 3;
    private static readonly TimeSpan WarmupTime = TimeSpan.FromMilliseconds(300);

    public static IReadOnlyList<BenchmarkResult> RunAll(int seed = 42) =>
    [
        .. TreeBenchmarks(seed),
        .. QueueBenchmarks(),
        .. SortBenchmarks(seed)
    ];

    public static IEnumerable<BenchmarkResult> TreeBenchmarks(int seed)
    {
        foreach (var (scenario, keys) in new[]
                 {
                     ("Claves ordenadas (peor caso BST)", Enumerable.Range(0, 5_000).ToArray()),
                     ("Claves aleatorias", Shuffled(5_000, seed))
                 })
        {
            int bstHeight = 0, avlHeight = 0;

            var bstMs = Measure(() =>
            {
                var bst = new UnbalancedBst<int, int>();
                foreach (var k in keys) bst.AddOrUpdate(k, k);
                foreach (var k in keys) bst.TryGetValue(k, out _);
                bstHeight = bst.Height;
            });

            var avlMs = Measure(() =>
            {
                var avl = new AvlTree<int, int>();
                foreach (var k in keys) avl.AddOrUpdate(k, k);
                foreach (var k in keys) avl.TryGetValue(k, out _);
                avlHeight = avl.Height;
            });

            yield return new BenchmarkResult(
                "Árbol binario", $"{scenario}: insertar + buscar", keys.Length,
                "BST sin balancear", bstMs, "AVL", avlMs,
                $"Altura BST = {bstHeight}, AVL = {avlHeight}");
        }
    }

    public static IEnumerable<BenchmarkResult> QueueBenchmarks()
    {
        foreach (var size in new[] { 1_000, 5_000 })
        {
            var tasks = Enumerable.Range(0, size)
                .Select(i => ScheduledTask.NoOp($"T{i}", (TaskPriority)(i % 4)))
                .ToArray();

            var naiveMs = Measure(() =>
            {
                var queue = new NaiveTaskQueue();
                foreach (var t in tasks) queue.Enqueue(t);
                while (queue.Count > 0) queue.Dequeue();
            });

            var heapMs = Measure(() =>
            {
                var queue = new PriorityTaskQueue(size);
                foreach (var t in tasks) queue.Enqueue(t);
                while (queue.TryDequeue(out _)) { }
            });

            yield return new BenchmarkResult(
                "Cola de prioridad", "Encolar n + desencolar n", size,
                "List + Sort por inserción", naiveMs, "Montículo binario", heapMs);
        }
    }

    public static IEnumerable<BenchmarkResult> SortBenchmarks(int seed)
    {
        foreach (var size in new[] { 5_000, 20_000 })
        {
            var source = Shuffled(size, seed);

            var bubbleMs = Measure(() => SortingAlgorithms.BubbleSort(source.ToArray()));
            var mergeMs = Measure(() => SortingAlgorithms.MergeSort(source.ToArray()));

            yield return new BenchmarkResult(
                "Ordenamiento", "Enteros aleatorios", size,
                "Bubble Sort", bubbleMs, "Merge Sort híbrido", mergeMs);
        }
    }

    private static double Measure(Action action)
    {
        // Calentamiento por tiempo: el JIT escalonado promueve a tier-1 (con PGO) en segundo plano
        // tras ~100 ms, así que se ejecuta al menos WarmupRuns veces y durante al menos WarmupTime.
        var warmup = Stopwatch.StartNew();
        for (var i = 0; i < WarmupRuns || warmup.Elapsed < WarmupTime; i++)
        {
            action();
        }

        var samples = new double[Repetitions];
        for (var i = 0; i < Repetitions; i++)
        {
            var sw = Stopwatch.StartNew();
            action();
            samples[i] = sw.Elapsed.TotalMilliseconds;
        }

        Array.Sort(samples);
        return samples[Repetitions / 2];
    }

    private static int[] Shuffled(int size, int seed)
    {
        var values = Enumerable.Range(0, size).ToArray();
        new Random(seed).Shuffle(values);
        return values;
    }
}
