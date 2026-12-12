using System.Runtime.InteropServices;
using OpenTK.Graphics.OpenGL4;

namespace SkyClaim;

[StructLayout(LayoutKind.Sequential)]
public struct Vertex
{
    public float X, Y, R, G, B, A;

    public Vertex(float x, float y, Rgba color)
    {
        X = x;
        Y = y;
        R = color.R;
        G = color.G;
        B = color.B;
        A = color.A;
    }
}

/// <summary>Owns the VAO/VBO and the shader; every shape on screen goes through Draw().</summary>
public sealed class Renderer : IDisposable
{
    private readonly Shader _shader;
    private readonly int _vao;
    private readonly int _vbo;

    /// <summary>Camera offset applied on top of the projection (screen shake).</summary>
    public Transform2D View { get; set; } = Transform2D.Identity;

    public Renderer()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Shaders");
        _shader = new Shader(Path.Combine(folder, "vertex.glsl"), Path.Combine(folder, "fragment.glsl"));

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();
        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);

        int stride = Marshal.SizeOf<Vertex>();
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));
        GL.EnableVertexAttribArray(1);

        GL.Enable(EnableCap.Blend);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
        GL.Enable(EnableCap.ProgramPointSize);
        GL.Enable(EnableCap.Multisample);
    }

    public void Begin()
    {
        View = Transform2D.Identity;
        _shader.Use();
        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
    }

    public void Draw(PrimitiveType type, Vertex[] vertices, Transform2D? model = null, float pointSize = 1f)
    {
        if (vertices.Length == 0) return;

        // Virtual pixels with y pointing down -> normalised device coordinates.
        var projection = new Transform2D(2f / Config.ScreenWidth, 0, 0, -2f / Config.ScreenHeight, -1f, 1f);

        _shader.SetMatrix("uProjection", projection * View);
        _shader.SetMatrix("uModel", model ?? Transform2D.Identity);
        _shader.SetFloat("uPointSize", pointSize);

        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * Marshal.SizeOf<Vertex>(),
            vertices, BufferUsageHint.StreamDraw);
        GL.DrawArrays(type, 0, vertices.Length);
    }

    public void Dispose()
    {
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
        _shader.Dispose();
    }
}
