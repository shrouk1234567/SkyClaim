using System.Numerics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace SkyClaim;

/// <summary>One frame of input, polled from OpenTK (or filled in by the self-test).</summary>
public sealed class Input
{
    private readonly List<Direction> _heldOrder = new();

    public Direction Held { get; set; }
    public Direction Pressed { get; set; }
    public bool Space { get; set; }
    public bool Pause { get; set; }
    public bool Restart { get; set; }
    public bool Enter { get; set; }
    public bool Back { get; set; }
    public bool Level3 { get; set; }
    public bool Click { get; set; }
    public bool MouseMoved { get; set; }
    public Vector2 Mouse { get; set; }

    private static readonly (Keys Key, Direction Dir)[] Arrows =
    {
        (Keys.Up, Direction.Up), (Keys.Down, Direction.Down),
        (Keys.Left, Direction.Left), (Keys.Right, Direction.Right),
    };

    public void Poll(KeyboardState keyboard, MouseState mouse, Vector2 virtualMouse)
    {
        Pressed = Direction.None;
        foreach (var (key, dir) in Arrows)
        {
            if (keyboard.IsKeyPressed(key)) Pressed = dir;

            // The most recently pressed arrow that is still down wins.
            if (!keyboard.IsKeyDown(key)) _heldOrder.Remove(dir);
            else if (!_heldOrder.Contains(dir)) _heldOrder.Add(dir);
        }
        Held = _heldOrder.Count > 0 ? _heldOrder[^1] : Direction.None;

        Space = keyboard.IsKeyPressed(Keys.Space);
        Pause = keyboard.IsKeyPressed(Keys.P);
        Restart = keyboard.IsKeyPressed(Keys.R);
        Enter = keyboard.IsKeyPressed(Keys.Enter) || keyboard.IsKeyPressed(Keys.KeyPadEnter);
        Back = keyboard.IsKeyPressed(Keys.Escape) || keyboard.IsKeyPressed(Keys.Backspace);
        Level3 = keyboard.IsKeyPressed(Keys.D3) || keyboard.IsKeyPressed(Keys.KeyPad3);

        Click = mouse.IsButtonPressed(MouseButton.Left);
        MouseMoved = Vector2.DistanceSquared(Mouse, virtualMouse) > 0.5f;
        Mouse = virtualMouse;
    }
}
