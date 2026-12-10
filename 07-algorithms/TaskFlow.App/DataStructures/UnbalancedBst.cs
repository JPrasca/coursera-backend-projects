namespace TaskFlow.App.DataStructures;

/// <summary>
/// Versión original (baseline) del árbol binario: BST sin balanceo.
/// Con claves aleatorias su altura es ~O(log n), pero con claves ordenadas degenera en una
/// lista enlazada (altura = n) y búsqueda/inserción pasan a O(n). Se conserva solo para comparar.
/// </summary>
public sealed class UnbalancedBst<TKey, TValue> where TKey : notnull
{
    private sealed class Node(TKey key, TValue value)
    {
        public readonly TKey Key = key;
        public TValue Value = value;
        public Node? Left;
        public Node? Right;
    }

    private readonly IComparer<TKey> _comparer;
    private Node? _root;

    public UnbalancedBst(IComparer<TKey>? comparer = null)
    {
        _comparer = comparer ?? Comparer<TKey>.Default;
    }

    public int Count { get; private set; }

    public void AddOrUpdate(TKey key, TValue value)
    {
        if (_root is null)
        {
            _root = new Node(key, value);
            Count++;
            return;
        }

        var current = _root;
        while (true)
        {
            var cmp = _comparer.Compare(key, current.Key);
            if (cmp == 0)
            {
                current.Value = value;
                return;
            }

            ref var next = ref cmp < 0 ? ref current.Left : ref current.Right;
            if (next is null)
            {
                next = new Node(key, value);
                Count++;
                return;
            }

            current = next;
        }
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        var node = _root;
        while (node is not null)
        {
            var cmp = _comparer.Compare(key, node.Key);
            if (cmp == 0)
            {
                value = node.Value;
                return true;
            }

            node = cmp < 0 ? node.Left : node.Right;
        }

        value = default!;
        return false;
    }

    /// <summary>Altura calculada por niveles (BFS) para no desbordar la pila en árboles degenerados.</summary>
    public int Height
    {
        get
        {
            if (_root is null)
            {
                return 0;
            }

            var height = 0;
            var level = new Queue<Node>();
            level.Enqueue(_root);
            while (level.Count > 0)
            {
                height++;
                for (var i = level.Count; i > 0; i--)
                {
                    var node = level.Dequeue();
                    if (node.Left is not null) level.Enqueue(node.Left);
                    if (node.Right is not null) level.Enqueue(node.Right);
                }
            }

            return height;
        }
    }
}
