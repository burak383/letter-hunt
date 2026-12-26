using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Botların yol bulması için 1 metrelik ızgara ve A* araması.</summary>
    public class NavGrid
    {
        const int N = (int)(ForestLayout.Half * 2);
        readonly bool[] walk = new bool[N * N];
        readonly float[] cost = new float[N * N];
        readonly int[] from = new int[N * N];
        readonly int[] stamp = new int[N * N];
        readonly bool[] closed = new bool[N * N];
        readonly List<int> heap = new List<int>();
        readonly List<float> keys = new List<float>();
        readonly ForestLayout map;
        int run;

        public NavGrid(ForestLayout map)
        {
            this.map = map;
            for (int i = 0; i < walk.Length; i++)
            {
                var p = Center(i);
                walk[i] = true;
                foreach (var o in map.Near(p))
                    if (o.Distance(p) < GameConfig.AgentRadius + 0.05f) { walk[i] = false; break; }
            }
        }

        static Vector2 Center(int i) { return new Vector2(i % N - ForestLayout.Half + 0.5f, i / N - ForestLayout.Half + 0.5f); }

        static int Index(Vector2 p)
        {
            int x = Mathf.Clamp((int)(p.x + ForestLayout.Half), 0, N - 1), y = Mathf.Clamp((int)(p.y + ForestLayout.Half), 0, N - 1);
            return y * N + x;
        }

        int NearestWalkable(Vector2 p)
        {
            int c = Index(p);
            if (walk[c]) return c;
            int best = -1; float bd = 1e9f;
            int cx = c % N, cy = c / N;
            for (int r = 1; r < 6 && best < 0; r++)
                for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(N - 1, cy + r); y++)
                    for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(N - 1, cx + r); x++)
                    {
                        int i = y * N + x;
                        float d = (Center(i) - p).sqrMagnitude;
                        if (walk[i] && d < bd) { bd = d; best = i; }
                    }
            return best < 0 ? c : best;
        }

        public bool Walkable(Vector2 p) { return walk[Index(p)]; }

        public bool FindPath(Vector2 a, Vector2 b, List<Vector2> path)
        {
            path.Clear();
            int s = NearestWalkable(a), g = NearestWalkable(b);
            run++;
            heap.Clear(); keys.Clear();
            Visit(s, 0f, -1); Push(s, 0f);
            var goal = Center(g);
            while (heap.Count > 0)
            {
                int c = Pop();
                if (closed[c]) continue;
                closed[c] = true;
                if (c == g)
                {
                    for (int i = g; i >= 0; i = from[i]) path.Add(Center(i));
                    path.Reverse();
                    return true;
                }
                int cx = c % N, cy = c / N;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int x = cx + dx, y = cy + dy;
                        if (x < 0 || y < 0 || x >= N || y >= N) continue;
                        int n = y * N + x;
                        if (!walk[n]) continue;
                        if (dx != 0 && dy != 0 && (!walk[cy * N + x] || !walk[y * N + cx])) continue;
                        float nc = cost[c] + (dx != 0 && dy != 0 ? 1.414f : 1f);
                        if (stamp[n] == run && cost[n] <= nc) continue;
                        Visit(n, nc, c);
                        Push(n, nc + (Center(n) - goal).magnitude);
                    }
            }
            return false;
        }

        void Visit(int i, float c, int f) { stamp[i] = run; cost[i] = c; from[i] = f; closed[i] = false; }

        void Push(int v, float k)
        {
            heap.Add(v); keys.Add(k);
            int i = heap.Count - 1;
            while (i > 0 && keys[(i - 1) / 2] > keys[i]) { Swap(i, (i - 1) / 2); i = (i - 1) / 2; }
        }

        int Pop()
        {
            int top = heap[0], last = heap.Count - 1;
            Swap(0, last); heap.RemoveAt(last); keys.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, m = i;
                if (l < last && keys[l] < keys[m]) m = l;
                if (l + 1 < last && keys[l + 1] < keys[m]) m = l + 1;
                if (m == i) return top;
                Swap(i, m); i = m;
            }
        }

        void Swap(int a, int b)
        {
            int t = heap[a]; heap[a] = heap[b]; heap[b] = t;
            float k = keys[a]; keys[a] = keys[b]; keys[b] = k;
        }
    }
}
