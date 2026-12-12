namespace SkyClaim;

/// <summary>A rectangular stone obstacle, in grid cells.</summary>
public readonly record struct BlockRect(int Col, int Row, int W, int H);

public sealed record LevelData(int Number, float[] BallSpeeds, int TargetPercent, BlockRect[] Blocks)
{
    public static readonly LevelData[] All =
    {
        new LevelData(1, new[] { 110f }, 55, new[]
        {
            new BlockRect(60, 24, 6, 6),
        }),
        new LevelData(2, new[] { 130f, 160f }, 65, new[]
        {
            new BlockRect(60, 12, 6, 5), new BlockRect(72, 36, 6, 6),
        }),
        new LevelData(3, new[] { 140f, 180f, 230f }, 75, new[]
        {
            new BlockRect(55, 10, 5, 5), new BlockRect(78, 24, 5, 8), new BlockRect(62, 40, 8, 4),
        }),
        new LevelData(4, new[] { 160f, 200f, 250f, 300f }, 80, new[]
        {
            new BlockRect(50, 10, 6, 5), new BlockRect(80, 12, 5, 6),
            new BlockRect(66, 28, 6, 6), new BlockRect(52, 42, 8, 4),
        }),
    };
}
