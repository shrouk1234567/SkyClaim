using OpenTK.Graphics.OpenGL4;

namespace SkyClaim;

/// <summary>Compiles and links the GLSL program and caches uniform locations.</summary>
public sealed class Shader : IDisposable
{
    private readonly int _handle;
    private readonly Dictionary<string, int> _locations = new();

    public Shader(string vertexPath, string fragmentPath)
    {
        int vertex = Compile(ShaderType.VertexShader, vertexPath);
        int fragment = Compile(ShaderType.FragmentShader, fragmentPath);

        _handle = GL.CreateProgram();
        GL.AttachShader(_handle, vertex);
        GL.AttachShader(_handle, fragment);
        GL.LinkProgram(_handle);
        GL.GetProgram(_handle, GetProgramParameterName.LinkStatus, out int linked);
        if (linked == 0)
            throw new InvalidOperationException("Shader link error: " + GL.GetProgramInfoLog(_handle));

        GL.DetachShader(_handle, vertex);
        GL.DetachShader(_handle, fragment);
        GL.DeleteShader(vertex);
        GL.DeleteShader(fragment);
    }

    private static int Compile(ShaderType type, string path)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, File.ReadAllText(path));
        GL.CompileShader(shader);
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0)
            throw new InvalidOperationException($"{path}: {GL.GetShaderInfoLog(shader)}");
        return shader;
    }

    public void Use() => GL.UseProgram(_handle);

    private int Location(string name)
    {
        if (_locations.TryGetValue(name, out int location)) return location;
        location = GL.GetUniformLocation(_handle, name);
        if (location < 0) throw new InvalidOperationException("Missing shader uniform: " + name);
        _locations[name] = location;
        return location;
    }

    public void SetMatrix(string name, Transform2D matrix) =>
        GL.UniformMatrix3(Location(name), 1, false, matrix.ToColumnMajor());

    public void SetFloat(string name, float value) => GL.Uniform1(Location(name), value);

    public void Dispose() => GL.DeleteProgram(_handle);
}
