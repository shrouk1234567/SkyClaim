using System.Numerics;

namespace SkyClaim;

public enum Direction { None, Up, Down, Left, Right }

public enum PlayerEvent { None, CaptureReady, Blocked }

/// <summary>The aircraft. Moves cell to cell with smooth interpolation.</summary>
public sealed class Player
{
    public int Col { get; private set; }
    public int Row { get; private set; }
    private int _nextCol, _nextRow;
    private int _anchorCol, _anchorRow;
    private float _progress;
    private Direction _queued;

    public bool Moving { get; private set; }
    public bool Drawing { get; set; }
    public Direction Heading { get; private set; } = Direction.Down;

    /// <summary>Smoothed rotation in radians; 0 means the nose points up.</summary>
    public float Angle { get; private set; } = MathF.PI;

    public List<(int Col, int Row)> Trail { get; } = new();

    public Vector2 Position => Moving
        ? Vector2.Lerp(Grid.CellCenter(Col, Row), Grid.CellCenter(_nextCol, _nextRow), _progress)
        : Grid.CellCenter(Col, Row);

    /// <summary>Exposed = outside safe territory, so enemies can hurt the aircraft.</summary>
    public bool IsExposed(Grid grid) => Trail.Count > 0 || (Moving && grid.Get(_nextCol, _nextRow) == Cell.Empty);

    public void Reset(int col, int row)
    {
        Col = _anchorCol = _nextCol = col;
        Row = _anchorRow = _nextRow = row;
        _progress = 0f;
        _queued = Direction.None;
        Moving = false;
        Drawing = false;
        Heading = Direction.Down;
        Angle = MathF.PI;
        Trail.Clear();
    }

    /// <summary>Back to where the current trail started (after a hit or a cancelled trail).</summary>
    public void ReturnToAnchor()
    {
        if (Trail.Count > 0) { Col = _anchorCol; Row = _anchorRow; }
        Moving = false;
        Drawing = false;
        _progress = 0f;
        _queued = Direction.None;
        Trail.Clear();
    }

    public void FinishCapture()
    {
        Trail.Clear();
        Drawing = false;
        Moving = false;
        _progress = 0f;
        _queued = Direction.None;
    }

    public PlayerEvent Update(float dt, Grid grid, Direction held, Direction pressed)
    {
        if (pressed != Direction.None) _queued = pressed;

        float target = Heading switch
        {
            Direction.Up => 0f,
            Direction.Right => MathF.PI / 2f,
            Direction.Down => MathF.PI,
            _ => -MathF.PI / 2f,
        };
        float difference = MathF.IEEERemainder(target - Angle, MathF.Tau);
        Angle += difference * MathF.Min(1f, dt * 18f);

        float budget = Config.PlayerSpeed * dt / Config.CellSize;   // distance in cells
        while (budget > 0f)
        {
            if (!Moving)
            {
                PlayerEvent start = TryStartStep(grid, held);
                if (start == PlayerEvent.Blocked) return PlayerEvent.Blocked;
                if (!Moving) break;
            }

            float advance = MathF.Min(budget, 1f - _progress);
            _progress += advance;
            budget -= advance;

            if (_progress >= 0.999f && Arrive(grid) == PlayerEvent.CaptureReady)
                return PlayerEvent.CaptureReady;
        }
        return PlayerEvent.None;
    }

    private PlayerEvent TryStartStep(Grid grid, Direction held)
    {
        Direction want = _queued != Direction.None ? _queued : held;
        _queued = Direction.None;

        if (Trail.Count > 0)
        {
            // While drawing the aircraft keeps flying; reversing is ignored.
            Direction dir = want != Direction.None && want != Opposite(Heading) ? want : Heading;
            if (!IsFree(grid, dir)) dir = Heading;
            if (!IsFree(grid, dir)) return PlayerEvent.Blocked;
            Begin(dir);
            return PlayerEvent.None;
        }

        if (want == Direction.None) return PlayerEvent.None;

        var (c, r) = Neighbour(want);
        Heading = want;
        if (!Grid.InBounds(c, r) || grid.IsBlock(c, r)) return PlayerEvent.None;
        if (grid.Get(c, r) == Cell.Empty && !Drawing) return PlayerEvent.None;  // press Space first
        Begin(want);
        return PlayerEvent.None;
    }

    private bool IsFree(Grid grid, Direction dir)
    {
        var (c, r) = Neighbour(dir);
        return Grid.InBounds(c, r) && !grid.IsBlock(c, r) && grid.Get(c, r) != Cell.Trail;
    }

    private void Begin(Direction dir)
    {
        Heading = dir;
        (_nextCol, _nextRow) = Neighbour(dir);
        _progress = 0f;
        Moving = true;
    }

    private PlayerEvent Arrive(Grid grid)
    {
        int fromCol = Col, fromRow = Row;
        Col = _nextCol;
        Row = _nextRow;
        Moving = false;
        _progress = 0f;

        if (grid.Get(Col, Row) == Cell.Empty)
        {
            if (Trail.Count == 0) { _anchorCol = fromCol; _anchorRow = fromRow; }
            grid.AddTrail(Col, Row);
            Trail.Add((Col, Row));
            return PlayerEvent.None;
        }

        return Trail.Count > 0 ? PlayerEvent.CaptureReady : PlayerEvent.None;
    }

    private (int, int) Neighbour(Direction dir) => dir switch
    {
        Direction.Up => (Col, Row - 1),
        Direction.Down => (Col, Row + 1),
        Direction.Left => (Col - 1, Row),
        Direction.Right => (Col + 1, Row),
        _ => (Col, Row),
    };

    private static Direction Opposite(Direction dir) => dir switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => Direction.None,
    };
}
