using System;
using System.Collections.Generic;

namespace Practicals.PR4
{
    // Static square grid, four directions and unit movement cost.
    public sealed class GridSearch
    {
        public readonly int Size;
        readonly bool[] walls;
        readonly int[] distance, parent, stamp;
        int sequence;
        readonly SortedSet<(int score, int remaining, int cell)> open =
            new SortedSet<(int, int, int)>();
        public int Expanded { get; private set; }

        public GridSearch(int size, bool[] blocked)
        {
            if (size < 1 || (long)size * size != blocked.Length)
                throw new ArgumentException("Expected a square grid");
            Size = size;
            walls = (bool[])blocked.Clone();
            distance = new int[walls.Length];
            parent = new int[walls.Length];
            stamp = new int[walls.Length];
        }

        public bool Walkable(int cell) => cell >= 0 && cell < walls.Length && !walls[cell];
        public int Manhattan(int a, int b) =>
            Math.Abs(a % Size - b % Size) + Math.Abs(a / Size - b / Size);

        public List<int> Find(int start, int goal, bool useAStar)
        {
            Expanded = 0;
            if (!Walkable(start) || !Walkable(goal)) return new List<int>();
            if (sequence == int.MaxValue) { Array.Clear(stamp, 0, stamp.Length); sequence = 0; }
            sequence++;
            open.Clear();
            distance[start] = 0;
            stamp[start] = sequence;
            parent[start] = -1;
            int first = useAStar ? Manhattan(start, goal) : 0;
            open.Add((first, first, start));
            while (open.Count > 0)
            {
                var next = open.Min;
                open.Remove(next);
                int cell = next.cell;
                Expanded++;
                if (cell == goal)
                {
                    var path = new List<int>();
                    for (int p = cell; p >= 0; p = parent[p]) path.Add(p);
                    path.Reverse();
                    return path;
                }
                if (cell % Size > 0) Visit(cell - 1, cell, goal, useAStar);
                if (cell % Size + 1 < Size) Visit(cell + 1, cell, goal, useAStar);
                Visit(cell - Size, cell, goal, useAStar);
                Visit(cell + Size, cell, goal, useAStar);
            }
            return new List<int>();
        }

        void Visit(int cell, int from, int goal, bool useAStar)
        {
            if (!Walkable(cell)) return;
            int cost = distance[from] + 1;
            int h = useAStar ? Manhattan(cell, goal) : 0;
            if (stamp[cell] == sequence)
            {
                if (cost >= distance[cell]) return;
                open.Remove((distance[cell] + h, h, cell));
            }
            stamp[cell] = sequence;
            distance[cell] = cost;
            parent[cell] = from;
            open.Add((cost + h, h, cell));
        }

        public static GridSearch FromRows(string text, out int start, out int goal)
        {
            string[] rows = text.Trim().Replace("\r", "").Split('\n');
            int size = rows.Length;
            bool[] walls = new bool[size * size];
            start = goal = -1;
            for (int y = 0; y < size; y++)
            {
                if (rows[y].Length != size) throw new ArgumentException("Expected a square map");
                for (int x = 0; x < size; x++)
                {
                    int cell = y * size + x;
                    char tile = rows[y][x];
                    walls[cell] = tile == '#';
                    if (tile == 'S') start = cell;
                    if (tile == 'G') goal = cell;
                }
            }
            if (start < 0 || goal < 0) throw new ArgumentException("Missing endpoints");
            return new GridSearch(size, walls);
        }

    }

    // One instance per agent. A goal event or a new grid invalidates the plan.
    public sealed class RoutePlanner
    {
        GridSearch grid;
        int goal;
        bool mode;
        IReadOnlyList<int> path;
        public int Searches { get; private set; }
        public IReadOnlyList<int> Plan(GridSearch map, int current, int target, bool useAStar, bool dirty)
        {
            if (dirty || grid != map || target != goal || mode != useAStar || path == null)
            {
                grid = map;
                goal = target;
                mode = useAStar;
                path = map.Find(current, target, useAStar);
                Searches++;
            }
            return path;
        }
    }
}
