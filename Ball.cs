using System.Numerics;

namespace SkyClaim;

/// <summary>An enemy ball. Moves with constant speed and bounces using its real radius.</summary>
public sealed class Ball
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Radius { get; }
    public float Speed { get; }
    public Rgba Color { get; }

    /// <summary>Counts down after a bounce; drives the squash-and-stretch scaling.</summary>
    public float Squash { get; set; }

    public Ball(Vector2 position, Vector2 direction, float speed, float radius, Rgba color)
    {
        Position = position;
        Speed = speed;
        Radius = radius;
        Color = color;
        Velocity = Vector2.Normalize(direction) * speed;
    }

    /// <summary>Moves the ball. Returns true if it touched the unfinished trail.</summary>
    public bool Update(float dt, Grid grid)
    {
        Squash = MathF.Max(0f, Squash - dt);

        // Small sub-steps so a fast ball can never tunnel through a thin wall.
        int steps = Math.Max(1, (int)MathF.Ceiling(Velocity.Length() * dt / 3f));
        float h = dt / steps;
        bool touchedTrail = false;

        for (int i = 0; i < steps; i++)
        {
            var nextX = new Vector2(Position.X + Velocity.X * h, Position.Y);
            if (grid.CircleTouches(nextX, Radius, Cell.Filled)) { Velocity.X = -Velocity.X; Squash = 0.15f; }
            else Position = nextX;

            var nextY = new Vector2(Position.X, Position.Y + Velocity.Y * h);
            if (grid.CircleTouches(nextY, Radius, Cell.Filled)) { Velocity.Y = -Velocity.Y; Squash = 0.15f; }
            else Position = nextY;

            if (grid.CircleTouches(Position, Radius, Cell.Trail)) touchedTrail = true;
        }
        return touchedTrail;
    }

    /// <summary>Enemy-to-enemy bounce. Directions are reflected; each ball keeps its own speed.</summary>
    public static void Collide(Ball a, Ball b)
    {
        Vector2 delta = b.Position - a.Position;
        float distance = delta.Length();
        if (distance <= 0.001f || distance >= a.Radius + b.Radius) return;

        Vector2 n = delta / distance;
        float towardB = Vector2.Dot(a.Velocity, n);
        float towardA = Vector2.Dot(b.Velocity, n);
        if (towardB > 0f) a.Velocity -= 2f * towardB * n;
        if (towardA < 0f) b.Velocity -= 2f * towardA * n;
    }

    /// <summary>Safety net: if a ball ever overlaps territory, move it to the nearest free spot.</summary>
    public void EnsureValid(Grid grid)
    {
        if (!grid.CircleTouches(Position, Radius, Cell.Filled)) return;

        float best = float.MaxValue;
        Vector2 bestPosition = Position;
        for (int r = 0; r < Config.Rows; r++)
        for (int c = 0; c < Config.Columns; c++)
        {
            Vector2 p = Grid.CellCenter(c, r);
            float d = Vector2.DistanceSquared(p, Position);
            if (d < best && !grid.CircleTouches(p, Radius, Cell.Filled)) { best = d; bestPosition = p; }
        }
        Position = bestPosition;
    }

    /// <summary>Creates the enemies of a level in valid, uncaptured, non-overlapping positions.</summary>
    public static List<Ball> Spawn(LevelData level, Grid grid, Random random)
    {
        Rgba[] colors = { Palette.BallRed, Palette.BallBlue, Palette.BallYellow, Palette.BallGreen };
        float[] radii = { 14f, 13f, 12f, 12f };
        var balls = new List<Ball>();

        for (int i = 0; i < level.BallSpeeds.Length; i++)
        {
            float radius = radii[i % radii.Length];
            Vector2 position = new(Config.FieldWidth / 2f, Config.FieldHeight / 2f);

            for (int attempt = 0; attempt < 1000; attempt++)
            {
                var p = new Vector2(
                    60f + (float)random.NextDouble() * (Config.FieldWidth - 120f),
                    150f + (float)random.NextDouble() * (Config.FieldHeight - 210f));

                if (grid.CircleTouches(p, radius + 4f, Cell.Filled)) continue;
                if (balls.Any(o => Vector2.Distance(o.Position, p) < 80f)) continue;
                position = p;
                break;
            }

            // 30..60 degrees in a random quadrant: never perfectly horizontal or vertical.
            float angle = (30f + (float)random.NextDouble() * 30f) * MathF.PI / 180f;
            var direction = new Vector2(
                MathF.Cos(angle) * (random.Next(2) == 0 ? -1f : 1f),
                MathF.Sin(angle) * (random.Next(2) == 0 ? -1f : 1f));

            balls.Add(new Ball(position, direction, level.BallSpeeds[i], radius, colors[i % colors.Length]));
        }
        return balls;
    }
}
