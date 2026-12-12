using System.Numerics;

namespace SkyClaim;

public enum ParticleKind { Dot, Confetti, Spark }

public sealed class Particle
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Gravity;
    public float Life;
    public float MaxLife;
    public float Size;
    public float Angle;
    public float Spin;
    public Rgba Color;
    public ParticleKind Kind;

    public float Alpha => Math.Clamp(Life / MaxLife * 2f, 0f, 1f);
}

public sealed class ParticleSystem
{
    private const int Limit = 1500;
    private readonly Random _random = new();

    public List<Particle> Items { get; } = new();

    public void Clear() => Items.Clear();

    public void Update(float dt)
    {
        foreach (Particle p in Items)
        {
            p.Velocity.Y += p.Gravity * dt;
            p.Position += p.Velocity * dt;
            p.Angle += p.Spin * dt;
            p.Life -= dt;
        }
        Items.RemoveAll(p => p.Life <= 0f);
    }

    private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

    private void Add(Particle p)
    {
        if (Items.Count < Limit) Items.Add(p);
    }

    /// <summary>Radial explosion (hits, captures, fireworks). Screen coordinates.</summary>
    public void Burst(Vector2 at, Rgba color, int count, float speed, ParticleKind kind = ParticleKind.Spark)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Range(0f, MathF.Tau);
            float v = Range(speed * 0.25f, speed);
            float life = Range(0.4f, 1.1f);
            Add(new Particle
            {
                Position = at,
                Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * v,
                Gravity = 120f,
                Life = life,
                MaxLife = life,
                Size = Range(3f, 7f),
                Color = color,
                Kind = kind,
            });
        }
    }

    /// <summary>One piece of confetti falling from the top of the screen.</summary>
    public void Confetti()
    {
        Rgba[] colors = { Palette.Pink, Palette.Gold, Palette.Cyan, Palette.Green, Palette.BallBlue };
        Add(new Particle
        {
            Position = new Vector2(Range(0f, Config.ScreenWidth), -10f),
            Velocity = new Vector2(Range(-50f, 50f), Range(90f, 190f)),
            Gravity = 15f,
            Life = 6f,
            MaxLife = 6f,
            Size = Range(7f, 13f),
            Angle = Range(0f, MathF.Tau),
            Spin = Range(-6f, 6f),
            Color = colors[_random.Next(colors.Length)],
            Kind = ParticleKind.Confetti,
        });
    }

    /// <summary>A glowing ember rising from the bottom (game-over screen).</summary>
    public void Ember()
    {
        float life = Range(3f, 6f);
        Add(new Particle
        {
            Position = new Vector2(Range(0f, Config.ScreenWidth), Config.ScreenHeight + 5f),
            Velocity = new Vector2(Range(-25f, 25f), Range(-160f, -60f)),
            Life = life,
            MaxLife = life,
            Size = Range(2f, 7f),
            Color = _random.Next(2) == 0 ? Palette.BallRed : Palette.Orange,
            Kind = ParticleKind.Dot,
        });
    }

    public Vector2 RandomSkyPoint() => new(Range(150f, Config.ScreenWidth - 150f), Range(100f, 420f));
}
