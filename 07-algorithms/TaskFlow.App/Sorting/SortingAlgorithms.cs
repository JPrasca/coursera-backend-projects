using System.Runtime.CompilerServices;

namespace TaskFlow.App.Sorting;

/// <summary>
/// Algoritmo de ordenamiento optimizado — Entregable 3.
/// Se parte de un Bubble Sort O(n²) y se reemplaza por un Merge Sort híbrido O(n log n):
/// <list type="number">
/// <item>Un único búfer auxiliar de n/2 elementos reservado una sola vez (no se asigna memoria por cada mezcla).</item>
/// <item>Insertion Sort para subarreglos de hasta <see cref="InsertionSortThreshold"/> elementos (menos sobrecarga recursiva).</item>
/// <item>Se omite la mezcla si las dos mitades ya están en orden: datos casi ordenados se procesan en ~O(n).</item>
/// <item>Es estable: elementos iguales conservan su orden relativo (clave al ordenar tareas por prioridad).</item>
/// </list>
/// </summary>
public static class SortingAlgorithms
{
    public const int InsertionSortThreshold = 16;

    /// <summary>
    /// Versión original (baseline): Bubble Sort clásico sin salida anticipada. O(n²) comparaciones
    /// en todos los casos y O(n²) intercambios en el peor caso.
    /// </summary>
    public static void BubbleSort<T>(IList<T> items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        comparer ??= Comparer<T>.Default;

        for (var i = 0; i < items.Count - 1; i++)
        {
            for (var j = 0; j < items.Count - 1 - i; j++)
            {
                if (comparer.Compare(items[j], items[j + 1]) > 0)
                {
                    (items[j], items[j + 1]) = (items[j + 1], items[j]);
                }
            }
        }
    }

    /// <summary>Merge Sort híbrido, estable, O(n log n) en el peor caso y O(n) de memoria auxiliar.</summary>
    public static void MergeSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        MergeSort(items.AsSpan(), comparer);
    }

    public static void MergeSort<T>(List<T> items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        MergeSort(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(items), comparer);
    }

    public static void MergeSort<T>(Span<T> items, IComparer<T>? comparer = null)
    {
        if (items.Length < 2)
        {
            return;
        }

        comparer ??= Comparer<T>.Default;
        var buffer = new T[items.Length / 2];
        try
        {
            SortRange(items, buffer, comparer);
        }
        finally
        {
            if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            {
                Array.Clear(buffer); // no retener referencias en el búfer temporal
            }
        }
    }

    private static void SortRange<T>(Span<T> items, T[] buffer, IComparer<T> comparer)
    {
        if (items.Length <= InsertionSortThreshold)
        {
            InsertionSort(items, comparer);
            return;
        }

        var mid = items.Length / 2;
        SortRange(items[..mid], buffer, comparer);
        SortRange(items[mid..], buffer, comparer);

        // Las mitades ya están en orden: no hace falta mezclar.
        if (comparer.Compare(items[mid - 1], items[mid]) <= 0)
        {
            return;
        }

        Merge(items, mid, buffer, comparer);
    }

    /// <summary>
    /// Copia solo la mitad izquierda al búfer y mezcla in situ: el índice de escritura nunca
    /// alcanza al de lectura de la mitad derecha, así que no se pisa nada sin leer.
    /// </summary>
    private static void Merge<T>(Span<T> items, int mid, T[] buffer, IComparer<T> comparer)
    {
        var left = buffer.AsSpan(0, mid);
        items[..mid].CopyTo(left);

        int i = 0, j = mid, k = 0;
        while (i < left.Length && j < items.Length)
        {
            // Estricto "<": ante empate gana la izquierda → estabilidad.
            items[k++] = comparer.Compare(items[j], left[i]) < 0 ? items[j++] : left[i++];
        }

        while (i < left.Length)
        {
            items[k++] = left[i++];
        }
    }

    private static void InsertionSort<T>(Span<T> items, IComparer<T> comparer)
    {
        for (var i = 1; i < items.Length; i++)
        {
            var current = items[i];
            var j = i - 1;
            while (j >= 0 && comparer.Compare(items[j], current) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }

            items[j + 1] = current;
        }
    }
}
