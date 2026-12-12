using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

namespace SkyClaim;

/// <summary>OpenTK window: creates the OpenGL 3.3 context and runs the update/render loop.</summary>
public sealed class SkyClaimWindow : GameWindow
{
    private readonly GameManager _game = new();
    private readonly Input _input = new();
    private Renderer? _renderer;
    private Scene? _scene;

    public SkyClaimWindow()
        : base(GameWindowSettings.Default, new NativeWindowSettings
        {
            Title = "SkyClaim - Claim the Sky",
            ClientSize = new OpenTK.Mathematics.Vector2i(Config.ScreenWidth, Config.ScreenHeight),
            API = ContextAPI.OpenGL,
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Core,
            Flags = ContextFlags.ForwardCompatible,
            NumberOfSamples = 4,
        })
    {
    }

    protected override void OnLoad()
    {
        base.OnLoad();
        VSync = VSyncMode.On;

        // Shrink the window if the screen is too small for 1280x800.
        var screen = Monitors.GetPrimaryMonitor().ClientArea.Size;
        float fit = MathF.Min(1f, MathF.Min(screen.X * 0.95f / Config.ScreenWidth,
                                            screen.Y * 0.88f / Config.ScreenHeight));
        ClientSize = new OpenTK.Mathematics.Vector2i(
            (int)(Config.ScreenWidth * fit), (int)(Config.ScreenHeight * fit));
        CenterWindow();

        _renderer = new Renderer();
        _scene = new Scene(_renderer);
    }

    /// <summary>Largest centred rectangle with the game's aspect ratio (letterboxing).</summary>
    private static (float X, float Y, float W, float H) Letterbox(float width, float height)
    {
        float scale = MathF.Min(width / Config.ScreenWidth, height / Config.ScreenHeight);
        float w = Config.ScreenWidth * scale, h = Config.ScreenHeight * scale;
        return ((width - w) / 2f, (height - h) / 2f, w, h);
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);

        var box = Letterbox(Math.Max(1, ClientSize.X), Math.Max(1, ClientSize.Y));
        var mouse = new System.Numerics.Vector2(
            (MousePosition.X - box.X) / box.W * Config.ScreenWidth,
            (MousePosition.Y - box.Y) / box.H * Config.ScreenHeight);

        _input.Poll(KeyboardState, MouseState, mouse);
        _game.Update((float)args.Time, _input);      // deltaTime drives all motion

        if (_game.ExitRequested) Close();
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);

        var box = Letterbox(Math.Max(1, FramebufferSize.X), Math.Max(1, FramebufferSize.Y));
        GL.ClearColor(0f, 0f, 0f, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.Viewport((int)box.X, (int)box.Y, Math.Max(1, (int)box.W), Math.Max(1, (int)box.H));

        _scene?.Render(_game);
        SwapBuffers();
    }

    protected override void OnFocusedChanged(FocusedChangedEventArgs e)
    {
        base.OnFocusedChanged(e);
        if (!e.IsFocused) _game.OnFocusLost();
    }

    protected override void OnUnload()
    {
        _renderer?.Dispose();
        base.OnUnload();
    }
}
