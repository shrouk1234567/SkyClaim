using System.Numerics;

namespace SkyClaim;

public enum Cell : byte { Empty, Filled, Trail }

/// <summary>
/// Territory grid. Positions passed in are "field-local" pixels (0,0 = top-left of the arena).
/// Flood fill uses 4-way neighbours, matching the aircraft's 4-way movement.
/// </summary>
public sealed class Grid
{
    private readonly Cell[] _cells = new Cell[Config.Columns * Config.Rows];
    private readonly bool[] _blocks = new bool[Config.Columns * Config.Rows];

    /// <summary>Capturable cells: the interior minus stone blocks.</summary>
    public int InteriorTotal { get; private set; }

    public int CapturedCount { get; private set; }

    public float CapturedPercent => 100f * CapturedCount / InteriorTotal;

    public Grid() => Reset();

    public static bool InBounds(int c, int r) => c >= 0 && r >= 0 && c < Config.Columns && r < Config.Rows;

    public static int Index(int c, int r) => r * Config.Columns + c;

    public static Vector2 CellCenter(int c, int r) =>
        new((c + 0.5f) * Config.CellSize, (r + 0.5f) * Config.CellSize);

    /// <summary>Anything outside the arena counts as solid.</summary>
    public Cell Get(int c, int r) => InBounds(c, r) ? _cells[Index(c, r)] : Cell.Filled;

    public bool IsBlock(int c, int r) => InBounds(c, r) && _blocks[Index(c, r)];

    public void Reset(IEnumerable<BlockRect>? blocks = null)
    {
        const int b = Config.SafeBorderCells;
        Array.Clear(_blocks);
        for (int r = 0; r < Config.Rows; r++)
        for (int c = 0; c < Config.Columns; c++)
        {
            bool border = c < b || r < b || c >= Config.Columns - b || r >= Config.Rows - b;
            _cells[Index(c, r)] = border ? Cell.Filled : Cell.Empty;
        }
        int blockCells = 0;
        foreach (BlockRect rect in blocks ?? Array.Empty<BlockRect>())
        for (int r = rect.Row; r < rect.Row + rect.H; r++)
        for (int c = rect.Col; c < rect.Col + rect.W; c++)
        {
            if (!InBounds(c, r) || _blocks[Index(c, r)]) continue;
            _blocks[Index(c, r)] = true;
            _cells[Index(c, r)] = Cell.Filled;     // solid for balls; never counted as captured
            blockCells++;
        }

        InteriorTotal = (Config.Columns - 2 * b) * (Config.Rows - 2 * b) - blockCells;
        CapturedCount = 0;
    }

    public void AddTrail(int c, int r)
    {
        if (InBounds(c, r) && _cells[Index(c, r)] == Cell.Empty)
            _cells[Index(c, r)] = Cell.Trail;
    }

    public void ClearTrail()
    {
        for (int i = 0; i < _cells.Length; i++)
            if (_cells[i] == Cell.Trail)
                _cells[i] = Cell.Empty;
    }

    /// <summary>True if the circle touches any cell of the given type (exact circle/square test).</summary>
    public bool CircleTouches(Vector2 center, float radius, Cell type)
    {
        int c0 = (int)MathF.Floor((center.X - radius) / Config.CellSize);
        int c1 = (int)MathF.Floor((center.X + radius) / Config.CellSize);
        int r0 = (int)MathF.Floor((center.Y - radius) / Config.CellSize);
        int r1 = (int)MathF.Floor((center.Y + radius) / Config.CellSize);

        for (int r = r0; r <= r1; r++)
        for (int c = c0; c <= c1; c++)
        {
            if (Get(c, r) != type) continue;
            float nx = Math.Clamp(center.X, c * Config.CellSize, (c + 1) * Config.CellSize);
            float ny = Math.Clamp(center.Y, r * Config.CellSize, (r + 1) * Config.CellSize);
            float dx = center.X - nx, dy = center.Y - ny;
            if (dx * dx + dy * dy < radius * radius) return true;
        }
        return false;
    }

    /// <summary>
    /// Turns the trail into territory, then captures every empty cell that no enemy can reach.
    /// Returns the indices of all newly captured cells.
    /// </summary>
    public List<int> CompleteCapture(IEnumerable<Vector2> enemyPositions)
    {
        var captured = new List<int>();
        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i] != Cell.Trail) continue;
            _cells[i] = Cell.Filled;
            captured.Add(i);
        }

        var reachable = new bool[_cells.Length];
        var stack = new Stack<int>();

        void Visit(int c, int r)
        {
            if (Get(c, r) != Cell.Empty) return;
            int index = Index(c, r);
            if (reachable[index]) return;
            reachable[index] = true;
            stack.Push(index);
        }

        foreach (Vector2 p in enemyPositions)
        {
            var (c, r) = NearestEmpty((int)(p.X / Config.CellSize), (int)(p.Y / Config.CellSize));
            if (c >= 0) Visit(c, r);

            while (stack.Count > 0)
            {
                int index = stack.Pop();
                int x = index % Config.Columns, y = index / Config.Columns;
                Visit(x + 1, y);
                Visit(x - 1, y);
                Visit(x, y + 1);
                Visit(x, y - 1);
            }
        }

        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i] != Cell.Empty || reachable[i]) continue;
            _cells[i] = Cell.Filled;
            captured.Add(i);
        }

        CapturedCount += captured.Count;
        return captured;
    }

    private (int, int) NearestEmpty(int col, int row)
    {
        if (Get(col, row) == Cell.Empty) return (col, row);

        int best = int.MaxValue, bestC = -1, bestR = -1;
        for (int r = 0; r < Config.Rows; r++)
        for (int c = 0; c < Config.Columns; c++)
        {
            if (_cells[Index(c, r)] != Cell.Empty) continue;
            int d = (c - col) * (c - col) + (r - row) * (r - row);
            if (d < best) { best = d; bestC = c; bestR = r; }
        }
        return (bestC, bestR);
    }
}
