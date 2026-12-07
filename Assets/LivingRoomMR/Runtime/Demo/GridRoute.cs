using System;
using System.Collections.Generic;

namespace LivingRoomMR
{
    public static class GridRoute
    {
        // Four-connected floor cells. A negative predecessor denotes an unvisited cell.
        public static int[] Find(bool[] occupied, int width, int start, int goal, Predicate<int> candidate = null)
        {
            if (occupied[start] || occupied[goal] || candidate?.Invoke(start) == true ||
                candidate?.Invoke(goal) == true) return Array.Empty<int>();
            int[] parent = new int[occupied.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = -1;
            parent[start] = start;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue();
                if (cell == goal)
                {
                    var route = new List<int>();
                    while (cell != start) { route.Add(cell); cell = parent[cell]; }
                    route.Add(start);
                    route.Reverse();
                    return route.ToArray();
                }
                if (cell % width + 1 < width) Visit(cell + 1, cell);
                if (cell % width > 0) Visit(cell - 1, cell);
                Visit(cell + width, cell);
                Visit(cell - width, cell);
            }
            return Array.Empty<int>();

            void Visit(int next, int from)
            {
                if (next < 0 || next >= occupied.Length || parent[next] >= 0 ||
                    occupied[next] || candidate?.Invoke(next) == true) return;
                parent[next] = from;
                queue.Enqueue(next);
            }
        }
    }
}
