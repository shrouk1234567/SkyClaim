using System.Numerics;

namespace SkyClaim;

/// <summary>
/// 3x3 homogeneous 2D matrix (column vectors):
///   | A  B  Tx |
///   | C  D  Ty |
///   | 0  0  1  |
/// In "p * q", q is applied to the vertex first.
/// </summary>
public readonly record struct Transform2D(float A, float B, float C, float D, float Tx, float Ty)
{
    public static readonly Transform2D Identity = new(1, 0, 0, 1, 0, 0);

    public static Transform2D Translate(float x, float y) => new(1, 0, 0, 1, x, y);

    public static Transform2D Translate(Vector2 v) => Translate(v.X, v.Y);

    public static Transform2D Rotate(float radians)
    {
        float c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Transform2D(c, -s, s, c, 0, 0);
    }

    public static Transform2D Scale(float sx, float sy) => new(sx, 0, 0, sy, 0, 0);

    public static Transform2D Shear(float kx, float ky) => new(1, kx, ky, 1, 0, 0);

    /// <summary>Mirror about the horizontal line y = axisY.</summary>
    public static Transform2D ReflectHorizontalAxis(float axisY) => new(1, 0, 0, -1, 0, 2f * axisY);

    public static Transform2D operator *(Transform2D p, Transform2D q) => new(
        p.A * q.A + p.B * q.C,
        p.A * q.B + p.B * q.D,
        p.C * q.A + p.D * q.C,
        p.C * q.B + p.D * q.D,
        p.A * q.Tx + p.B * q.Ty + p.Tx,
        p.C * q.Tx + p.D * q.Ty + p.Ty);

    /// <summary>Column-major array as expected by glUniformMatrix3fv.</summary>
    public float[] ToColumnMajor() => new[] { A, C, 0f, B, D, 0f, Tx, Ty, 1f };
}
