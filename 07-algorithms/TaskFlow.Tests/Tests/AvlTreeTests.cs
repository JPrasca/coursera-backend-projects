using TaskFlow.App.DataStructures;

namespace TaskFlow.Tests.Tests;

[TestFixture]
public class AvlTreeTests
{
    [Test]
    public void SortedInsertions_KeepLogarithmicHeight_WhileBstDegenerates()
    {
        const int n = 10_000;
        var avl = new AvlTree<int, int>();
        var bst = new UnbalancedBst<int, int>();

        for (var i = 0; i < n; i++)
        {
            avl.AddOrUpdate(i, i);
            bst.AddOrUpdate(i, i);
        }

        var avlBound = (int)Math.Ceiling(1.44 * Math.Log2(n + 2));
        Assert.Multiple(() =>
        {
            Assert.That(avl.Count, Is.EqualTo(n));
            Assert.That(avl.Height, Is.LessThanOrEqualTo(avlBound));
            Assert.That(bst.Height, Is.EqualTo(n), "El BST sin balancear degenera en lista con claves ordenadas.");
            Assert.That(avl.ValidateInvariants(), Is.True);
        });
    }

    [Test]
    public void RandomOperations_MatchSortedDictionary_AndKeepInvariants()
    {
        var random = new Random(7);
        var avl = new AvlTree<int, string>();
        var reference = new SortedDictionary<int, string>();

        for (var i = 0; i < 20_000; i++)
        {
            var key = random.Next(0, 2_000);
            if (random.NextDouble() < 0.35)
            {
                Assert.That(avl.Remove(key), Is.EqualTo(reference.Remove(key)));
            }
            else
            {
                avl.AddOrUpdate(key, $"v{i}");
                reference[key] = $"v{i}";
            }
        }

        Assert.Multiple(() =>
        {
            Assert.That(avl.Count, Is.EqualTo(reference.Count));
            Assert.That(avl.InOrder(), Is.EqualTo(reference));
            Assert.That(avl.ValidateInvariants(), Is.True);
        });
    }

    [Test]
    public void AddOrUpdate_ExistingKey_UpdatesValueWithoutGrowing()
    {
        var avl = new AvlTree<string, int>(StringComparer.OrdinalIgnoreCase);
        avl.AddOrUpdate("tarea", 1);
        avl.AddOrUpdate("TAREA", 2);

        Assert.Multiple(() =>
        {
            Assert.That(avl.Count, Is.EqualTo(1));
            Assert.That(avl.TryGetValue("Tarea", out var value), Is.True);
            Assert.That(value, Is.EqualTo(2));
        });
    }

    [Test]
    public void Range_ReturnsOnlyKeysInsideBounds_InOrder()
    {
        var avl = new AvlTree<int, int>();
        foreach (var k in new[] { 50, 10, 90, 30, 70, 20, 80, 40, 60 })
        {
            avl.AddOrUpdate(k, k * 10);
        }

        Assert.Multiple(() =>
        {
            Assert.That(avl.Range(25, 65).Select(kv => kv.Key), Is.EqualTo(new[] { 30, 40, 50, 60 }));
            Assert.That(avl.Range(65, 25), Is.Empty);
        });
    }

    [Test]
    public void EmptyTree_HandlesQueriesSafely()
    {
        var avl = new AvlTree<int, int>();

        Assert.Multiple(() =>
        {
            Assert.That(avl.Height, Is.Zero);
            Assert.That(avl.TryGetValue(1, out _), Is.False);
            Assert.That(avl.Remove(1), Is.False);
            Assert.That(avl.InOrder(), Is.Empty);
        });
    }
}
