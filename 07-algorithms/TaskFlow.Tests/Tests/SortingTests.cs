using TaskFlow.App.Scheduling;
using TaskFlow.App.Sorting;

namespace TaskFlow.Tests.Tests;

[TestFixture]
public class SortingTests
{
    private static IEnumerable<TestCaseData> Inputs()
    {
        var random = new Random(11);
        yield return new TestCaseData(Array.Empty<int>()).SetName("Vacío");
        yield return new TestCaseData(new[] { 1 }).SetName("Un elemento");
        yield return new TestCaseData(Enumerable.Range(0, 1_000).ToArray()).SetName("Ya ordenado");
        yield return new TestCaseData(Enumerable.Range(0, 1_000).Reverse().ToArray()).SetName("Orden inverso");
        yield return new TestCaseData(Enumerable.Repeat(5, 500).ToArray()).SetName("Todos iguales");
        yield return new TestCaseData(Enumerable.Range(0, 5_000).Select(_ => random.Next(-1_000, 1_000)).ToArray()).SetName("Aleatorio con duplicados");
        yield return new TestCaseData(Enumerable.Range(0, 17).Select(_ => random.Next()).ToArray()).SetName("Justo sobre el umbral de insertion sort");
    }

    [TestCaseSource(nameof(Inputs))]
    public void MergeSort_ProducesSameResultAsArraySort(int[] input)
    {
        var expected = input.ToArray();
        Array.Sort(expected);
        var actual = input.ToArray();

        SortingAlgorithms.MergeSort(actual);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCaseSource(nameof(Inputs))]
    public void BubbleSort_Baseline_IsCorrectButQuadratic(int[] input)
    {
        var expected = input.ToArray();
        Array.Sort(expected);
        var actual = input.ToList();

        SortingAlgorithms.BubbleSort(actual);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void MergeSort_IsStable_WhenSortingTasksByPriority()
    {
        var random = new Random(5);
        var tasks = Enumerable.Range(0, 3_000)
            .Select(i => ScheduledTask.NoOp($"T{i}", (TaskPriority)random.Next(0, 4)))
            .ToList();
        var expected = tasks.OrderByDescending(t => t.Priority).Select(t => t.Id).ToList();

        SortingAlgorithms.MergeSort(tasks, Comparer<ScheduledTask>.Create((a, b) => b.Priority.CompareTo(a.Priority)));

        Assert.That(tasks.Select(t => t.Id), Is.EqualTo(expected));
    }

    [Test]
    public void MergeSort_UsesCustomComparer()
    {
        var words = new[] { "pera", "Manzana", "banano", "Uva" };

        SortingAlgorithms.MergeSort(words, StringComparer.OrdinalIgnoreCase);

        Assert.That(words, Is.EqualTo(new[] { "banano", "Manzana", "pera", "Uva" }));
    }

    [Test]
    public void MergeSort_IsMuchFasterThanBubbleSort_OnLargeInput()
    {
        var data = Enumerable.Range(0, 8_000).Select(i => (i * 7919) % 8_000).ToArray();

        var bubble = System.Diagnostics.Stopwatch.StartNew();
        SortingAlgorithms.BubbleSort(data.ToArray());
        bubble.Stop();

        var merge = System.Diagnostics.Stopwatch.StartNew();
        SortingAlgorithms.MergeSort(data.ToArray());
        merge.Stop();

        Assert.That(merge.Elapsed * 10, Is.LessThan(bubble.Elapsed),
            $"Merge: {merge.Elapsed.TotalMilliseconds:F2} ms, Bubble: {bubble.Elapsed.TotalMilliseconds:F2} ms");
    }
}
