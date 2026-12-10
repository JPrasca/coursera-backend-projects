namespace TaskFlow.App.DataStructures;

/// <summary>
/// Árbol binario de búsqueda auto-balanceado (AVL) — Entregable 1.
/// Tras cada inserción o eliminación se recalculan alturas y se aplican rotaciones
/// (simple o doble) para mantener |altura(izq) - altura(der)| &lt;= 1 en todos los nodos.
/// Así la altura queda acotada en ~1,44·log2(n) y búsqueda, inserción y eliminación son O(log n)
/// incluso con datos de entrada ya ordenados (el peor caso del BST sin balancear).
/// </summary>
public sealed class AvlTree<TKey, TValue> where TKey : notnull
{
    private sealed class Node(TKey key, TValue value)
    {
        public TKey Key = key;
        public TValue Value = value;
        public Node? Left;
        public Node? Right;
        public int Height = 1;
    }

    private readonly IComparer<TKey> _comparer;
    private Node? _root;

    public AvlTree(IComparer<TKey>? comparer = null)
    {
        _comparer = comparer ?? Comparer<TKey>.Default;
    }

    public int Count { get; private set; }

    /// <summary>Altura del árbol (0 si está vacío). Se lee en O(1) porque cada nodo la cachea.</summary>
    public int Height => HeightOf(_root);

    /// <summary>Inserta la clave o actualiza su valor si ya existe. O(log n).</summary>
    public void AddOrUpdate(TKey key, TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        _root = Insert(_root, key, value);
    }

    /// <summary>Elimina la clave si existe. O(log n).</summary>
    public bool Remove(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var removed = false;
        _root = Remove(_root, key, ref removed);
        if (removed)
        {
            Count--;
        }

        return removed;
    }

    /// <summary>Búsqueda iterativa (sin recursión ni asignaciones). O(log n).</summary>
    public bool TryGetValue(TKey key, out TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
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

    public bool ContainsKey(TKey key) => TryGetValue(key, out _);

    /// <summary>Recorrido en orden (claves ascendentes) iterativo con pila explícita. O(n).</summary>
    public IEnumerable<KeyValuePair<TKey, TValue>> InOrder()
    {
        var stack = new Stack<Node>(Height);
        var current = _root;
        while (current is not null || stack.Count > 0)
        {
            while (current is not null)
            {
                stack.Push(current);
                current = current.Left;
            }

            current = stack.Pop();
            yield return new KeyValuePair<TKey, TValue>(current.Key, current.Value);
            current = current.Right;
        }
    }

    /// <summary>
    /// Consulta por rango [from, to] con poda de subárboles: O(log n + k), donde k es el número de resultados.
    /// </summary>
    public IReadOnlyList<KeyValuePair<TKey, TValue>> Range(TKey from, TKey to)
    {
        var result = new List<KeyValuePair<TKey, TValue>>();
        if (_comparer.Compare(from, to) > 0)
        {
            return result;
        }

        CollectRange(_root, from, to, result);
        return result;
    }

    /// <summary>
    /// Verifica las invariantes del AVL: orden BST, alturas cacheadas correctas y factor de balance en [-1, 1].
    /// Se usa en las pruebas automatizadas.
    /// </summary>
    public bool ValidateInvariants() => Validate(_root, hasMin: false, default!, hasMax: false, default!).Valid;

    private Node Insert(Node? node, TKey key, TValue value)
    {
        if (node is null)
        {
            Count++;
            return new Node(key, value);
        }

        var cmp = _comparer.Compare(key, node.Key);
        if (cmp < 0)
        {
            node.Left = Insert(node.Left, key, value);
        }
        else if (cmp > 0)
        {
            node.Right = Insert(node.Right, key, value);
        }
        else
        {
            node.Value = value;
            return node;
        }

        return Rebalance(node);
    }

    private Node? Remove(Node? node, TKey key, ref bool removed)
    {
        if (node is null)
        {
            return null;
        }

        var cmp = _comparer.Compare(key, node.Key);
        if (cmp < 0)
        {
            node.Left = Remove(node.Left, key, ref removed);
        }
        else if (cmp > 0)
        {
            node.Right = Remove(node.Right, key, ref removed);
        }
        else
        {
            removed = true;
            if (node.Left is null)
            {
                return node.Right;
            }

            if (node.Right is null)
            {
                return node.Left;
            }

            // Dos hijos: se reemplaza por el sucesor en orden (mínimo del subárbol derecho).
            var successor = node.Right;
            while (successor.Left is not null)
            {
                successor = successor.Left;
            }

            node.Key = successor.Key;
            node.Value = successor.Value;
            node.Right = RemoveMin(node.Right);
        }

        return Rebalance(node);
    }

    private static Node? RemoveMin(Node node)
    {
        if (node.Left is null)
        {
            return node.Right;
        }

        node.Left = RemoveMin(node.Left);
        return Rebalance(node);
    }

    private static Node Rebalance(Node node)
    {
        UpdateHeight(node);
        var balance = BalanceFactor(node);

        if (balance > 1)
        {
            // Caso Izquierda-Derecha: rotación doble.
            if (BalanceFactor(node.Left!) < 0)
            {
                node.Left = RotateLeft(node.Left!);
            }

            return RotateRight(node); // Caso Izquierda-Izquierda.
        }

        if (balance < -1)
        {
            // Caso Derecha-Izquierda: rotación doble.
            if (BalanceFactor(node.Right!) > 0)
            {
                node.Right = RotateRight(node.Right!);
            }

            return RotateLeft(node); // Caso Derecha-Derecha.
        }

        return node;
    }

    private static Node RotateRight(Node y)
    {
        var x = y.Left!;
        y.Left = x.Right;
        x.Right = y;
        UpdateHeight(y);
        UpdateHeight(x);
        return x;
    }

    private static Node RotateLeft(Node x)
    {
        var y = x.Right!;
        x.Right = y.Left;
        y.Left = x;
        UpdateHeight(x);
        UpdateHeight(y);
        return y;
    }

    private static int HeightOf(Node? node) => node?.Height ?? 0;

    private static int BalanceFactor(Node node) => HeightOf(node.Left) - HeightOf(node.Right);

    private static void UpdateHeight(Node node) =>
        node.Height = 1 + Math.Max(HeightOf(node.Left), HeightOf(node.Right));

    private void CollectRange(Node? node, TKey from, TKey to, List<KeyValuePair<TKey, TValue>> result)
    {
        if (node is null)
        {
            return;
        }

        var cmpFrom = _comparer.Compare(node.Key, from);
        var cmpTo = _comparer.Compare(node.Key, to);

        if (cmpFrom > 0)
        {
            CollectRange(node.Left, from, to, result);
        }

        if (cmpFrom >= 0 && cmpTo <= 0)
        {
            result.Add(new KeyValuePair<TKey, TValue>(node.Key, node.Value));
        }

        if (cmpTo < 0)
        {
            CollectRange(node.Right, from, to, result);
        }
    }

    private (bool Valid, int Height) Validate(Node? node, bool hasMin, TKey min, bool hasMax, TKey max)
    {
        if (node is null)
        {
            return (true, 0);
        }

        if ((hasMin && _comparer.Compare(node.Key, min) <= 0) || (hasMax && _comparer.Compare(node.Key, max) >= 0))
        {
            return (false, 0);
        }

        var left = Validate(node.Left, hasMin, min, hasMax: true, node.Key);
        var right = Validate(node.Right, hasMin: true, node.Key, hasMax, max);
        var height = 1 + Math.Max(left.Height, right.Height);
        var valid = left.Valid
            && right.Valid
            && Math.Abs(left.Height - right.Height) <= 1
            && node.Height == height;

        return (valid, height);
    }
}
