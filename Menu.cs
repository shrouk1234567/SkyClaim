using System.Numerics;

namespace SkyClaim;

public sealed class Button
{
    public const float Width = 320f;
    public const float Height = 50f;

    public string Label { get; }
    public Vector2 Center { get; }
    public Action Action { get; }

    public Button(string label, float x, float y, Action action)
    {
        Label = label;
        Center = new Vector2(x, y);
        Action = action;
    }

    public bool Contains(Vector2 p) =>
        MathF.Abs(p.X - Center.X) <= Width / 2f && MathF.Abs(p.Y - Center.Y) <= Height / 2f;
}

/// <summary>Keyboard and mouse driven button list.</summary>
public sealed class Menu
{
    public List<Button> Buttons { get; } = new();
    public int Selected { get; private set; }

    public void Set(params Button[] buttons)
    {
        Buttons.Clear();
        Buttons.AddRange(buttons);
        Selected = 0;
    }

    public void Update(Input input)
    {
        if (Buttons.Count == 0) return;

        if (input.Pressed == Direction.Up || input.Pressed == Direction.Left)
            Selected = (Selected + Buttons.Count - 1) % Buttons.Count;
        if (input.Pressed == Direction.Down || input.Pressed == Direction.Right)
            Selected = (Selected + 1) % Buttons.Count;

        int hover = Buttons.FindIndex(b => b.Contains(input.Mouse));
        if (hover >= 0 && input.MouseMoved) Selected = hover;

        if (input.Click && hover >= 0) Buttons[hover].Action();
        else if (input.Enter) Buttons[Selected].Action();
    }
}
