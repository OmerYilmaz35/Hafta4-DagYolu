using System;
using System.Collections.Generic;

/// <summary>
/// Ek Görev (+5): A* açık listesi için O(log n) ikili yığın (MinHeap).
/// </summary>
public class MinHeap<T> where T : IComparable<T>
{
    readonly List<T> items = new();

    public int Count => items.Count;

    public void Push(T item)
    {
        items.Add(item);
        SiftUp(items.Count - 1);
    }

    public T Pop()
    {
        T root = items[0];
        int last = items.Count - 1;
        items[0] = items[last];
        items.RemoveAt(last);
        if (items.Count > 0) SiftDown(0);
        return root;
    }

    void SiftUp(int i)
    {
        while (i > 0)
        {
            int parent = (i - 1) >> 1;
            if (items[i].CompareTo(items[parent]) >= 0) break;
            (items[i], items[parent]) = (items[parent], items[i]);
            i = parent;
        }
    }

    void SiftDown(int i)
    {
        int n = items.Count;
        while (true)
        {
            int left = (i << 1) + 1;
            int right = left + 1;
            int smallest = i;

            if (left < n && items[left].CompareTo(items[smallest]) < 0) smallest = left;
            if (right < n && items[right].CompareTo(items[smallest]) < 0) smallest = right;
            if (smallest == i) break;

            (items[i], items[smallest]) = (items[smallest], items[i]);
            i = smallest;
        }
    }
}
