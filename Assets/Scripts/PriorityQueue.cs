using System;
using System.Collections.Generic;

public class PriorityQueue<T>
{
    private List<(T item, float priority)> heap = new();

    public int Count => heap.Count;

    public void Enqueue(T item, float priority)
    {
        heap.Add((item, priority));
        SiftUp(heap.Count - 1);
    }

    public T Dequeue()
    {
        var root = heap[0].item;
        var last = heap[^1];
        heap.RemoveAt(heap.Count - 1);

        if (heap.Count > 0)
        {
            heap[0] = last;
            SiftDown(0);
        }

        return root;
    }

    void SiftUp(int i)
    {
        while (i > 0)
        {
            int p = (i - 1) / 2;
            if (heap[i].priority >= heap[p].priority) break;
            (heap[i], heap[p]) = (heap[p], heap[i]);
            i = p;
        }
    }

    void SiftDown(int i)
    {
        int n = heap.Count;

        while (true)
        {
            int l = i * 2 + 1;
            int r = i * 2 + 2;
            int smallest = i;

            if (l < n && heap[l].priority < heap[smallest].priority)
                smallest = l;
            if (r < n && heap[r].priority < heap[smallest].priority)
                smallest = r;

            if (smallest == i) break;

            (heap[i], heap[smallest]) = (heap[smallest], heap[i]);
            i = smallest;
        }
    }
}