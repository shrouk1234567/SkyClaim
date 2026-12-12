using System.Numerics;
using OpenTK.Graphics.OpenGL4;

namespace SkyClaim;

/// <summary>Reusable drawing functions built on the Renderer.</summary>
public static class Shapes
{
    public static void Line(Renderer r, Vector2 a, Vector2 b, Rgba color, Transform2D? model = null)
    {
        r.Draw(PrimitiveType.Lines, new[] { new Vertex(a.X, a.Y, color), new Vertex(b.X, b.Y, color) }, model);
    }

    /// <summary>A wide line made of a triangle strip (core profile has no wide GL lines).</summary>
    public static void ThickLine(Renderer r, Vector2 a, Vector2 b, float width, Rgba color, Transform2D? model = null)
    {
        Vector2 d = b - a;
        if (d.LengthSquared() < 0.0001f) return;
        Vector2 n = Vector2.Normalize(new Vector2(-d.Y, d.X)) * (width / 2f);
        r.Draw(PrimitiveType.TriangleStrip, new[]
        {
            new Vertex(a.X + n.X, a.Y + n.Y, color), new Vertex(a.X - n.X, a.Y - n.Y, color),
            new Vertex(b.X + n.X, b.Y + n.Y, color), new Vertex(b.X - n.X, b.Y - n.Y, color),
        }, model);
    }

    public static void Circle(Renderer r, Vector2 center, float radius, Rgba color, Transform2D? model = null)
    {
        Ellipse(r, center, radius, radius, color, model);
    }

    public static void Ellipse(Renderer r, Vector2 center, float rx, float ry, Rgba color, Transform2D? model = null)
    {
        Gradient(r, center, rx, ry, color, color, model);
    }

    /// <summary>Filled ellipse whose vertex colours blend from the centre to the rim.</summary>
    public static void Gradient(Renderer r, Vector2 center, float rx, float ry, Rgba inner, Rgba outer,
        Transform2D? model = null)
    {
        const int segments = 32;
        var v = new Vertex[segments + 2];
        v[0] = new Vertex(center.X, center.Y, inner);
        for (int i = 0; i <= segments; i++)
        {
            float t = i * MathF.Tau / segments;
            v[i + 1] = new Vertex(center.X + MathF.Cos(t) * rx, center.Y + MathF.Sin(t) * ry, outer);
        }
        r.Draw(PrimitiveType.TriangleFan, v, model);
    }

    public static void Ring(Renderer r, Vector2 center, float radius, Rgba color, Transform2D? model = null)
    {
        const int segments = 40;
        var v = new Vertex[segments];
        for (int i = 0; i < segments; i++)
        {
            float t = i * MathF.Tau / segments;
            v[i] = new Vertex(center.X + MathF.Cos(t) * radius, center.Y + MathF.Sin(t) * radius, color);
        }
        r.Draw(PrimitiveType.LineLoop, v, model);
    }

    public static void Polygon(Renderer r, Rgba color, Transform2D? model, params Vector2[] points)
    {
        r.Draw(PrimitiveType.TriangleFan,
            points.Select(p => new Vertex(p.X, p.Y, color)).ToArray(), model);
    }

    public static void Rect(Renderer r, float x, float y, float w, float h, Rgba color, Transform2D? model = null)
    {
        VerticalGradient(r, x, y, w, h, color, color, model);
    }

    public static void VerticalGradient(Renderer r, float x, float y, float w, float h, Rgba top, Rgba bottom,
        Transform2D? model = null)
    {
        r.Draw(PrimitiveType.TriangleStrip, new[]
        {
            new Vertex(x, y, top), new Vertex(x, y + h, bottom),
            new Vertex(x + w, y, top), new Vertex(x + w, y + h, bottom),
        }, model);
    }

    public static void Outline(Renderer r, float x, float y, float w, float h, Rgba color)
    {
        r.Draw(PrimitiveType.LineLoop, new[]
        {
            new Vertex(x, y, color), new Vertex(x + w, y, color),
            new Vertex(x + w, y + h, color), new Vertex(x, y + h, color),
        });
    }

    /// <summary>Appends a rectangle as two triangles to a batch.</summary>
    public static void AddQuad(List<Vertex> batch, float x, float y, float w, float h, Rgba color)
    {
        batch.Add(new Vertex(x, y, color));
        batch.Add(new Vertex(x + w, y, color));
        batch.Add(new Vertex(x + w, y + h, color));
        batch.Add(new Vertex(x, y, color));
        batch.Add(new Vertex(x + w, y + h, color));
        batch.Add(new Vertex(x, y + h, color));
    }
}
