using System.Numerics;
using OpenTK.Graphics.OpenGL4;

namespace SkyClaim;

/// <summary>Decides what each game state looks like. Reads the GameManager, never changes it.</summary>
public sealed class Scene
{
    private const float Mid = Config.ScreenWidth / 2f;
    private readonly Renderer _r;
    private readonly Vector2[] _stars;
    private readonly Vertex[] _wood;
    private readonly Vertex[] _grain;

    public Scene(Renderer renderer)
    {
        _r = renderer;
        var random = new Random(42);

        _stars = new Vector2[160];
        for (int i = 0; i < _stars.Length; i++)
            _stars[i] = new Vector2(random.Next(Config.ScreenWidth), random.Next(Config.ScreenHeight));

        // Wooden plank floor, built once.
        var planks = new List<Vertex>();
        var grain = new List<Vertex>();
        const float plankHeight = 42f, plankLength = 200f;
        for (int row = 0; row * plankHeight < Config.FieldHeight; row++)
        {
            float y = Config.FieldY + row * plankHeight;
            float offset = row % 3 * 70f;
            for (float start = -offset; start < Config.FieldWidth; start += plankLength)
            {
                float left = Config.FieldX + MathF.Max(0f, start);
                float right = Config.FieldX + MathF.Min(Config.FieldWidth, start + plankLength);
                float shade = 0.82f + (float)random.NextDouble() * 0.28f;
                Shapes.AddQuad(planks, left, y, right - left, plankHeight, Palette.Wood.Shade(shade));
                Shapes.AddQuad(planks, left, y, 2f, plankHeight, Palette.Wood.Shade(0.45f));

                for (int i = 0; i < 3; i++)
                {
                    float gy = y + 8f + i * 12f + random.Next(5);
                    float gx = left + random.Next(30);
                    Rgba color = Palette.Wood.Shade(0.62f).Fade(0.8f);
                    grain.Add(new Vertex(gx, gy, color));
                    grain.Add(new Vertex(MathF.Min(right, gx + 50 + random.Next(100)), gy + random.Next(3) - 1, color));
                }
            }
            Shapes.AddQuad(planks, Config.FieldX, y, Config.FieldWidth, 2f, Palette.Wood.Shade(0.45f));
        }
        _wood = planks.ToArray();
        _grain = grain.ToArray();
    }

    public void Render(GameManager game)
    {
        _r.Begin();
        DrawSky(game.Time);

        switch (game.State)
        {
            case GameState.MainMenu: DrawMainMenu(game); break;
            case GameState.Instructions: DrawInstructions(); break;
            case GameState.Controls: DrawControls(); break;
            case GameState.Playing: DrawGameplay(game); break;
            case GameState.Paused: DrawGameplay(game); DrawPause(); break;
            case GameState.LevelComplete: DrawGameplay(game); DrawLevelComplete(game); break;
            case GameState.Victory: DrawVictory(game); break;
            case GameState.GameOver: DrawGameOver(game); break;
        }

        DrawButtons(game);
        DrawParticles(game);

        // Fade-in transition between screens (pause stays crisp).
        if (game.Fade > 0f && game.State != GameState.Paused)
            Shapes.Rect(_r, 0, 0, Config.ScreenWidth, Config.ScreenHeight, Palette.Background.Fade(game.Fade));
    }

    // ------------------------------------------------------------------ shared pieces

    private void DrawSky(float time)
    {
        Shapes.VerticalGradient(_r, 0, 0, Config.ScreenWidth, Config.ScreenHeight,
            Palette.Background, Rgba.Hex(0x1B1440));

        var points = new Vertex[_stars.Length];
        for (int i = 0; i < _stars.Length; i++)
        {
            float speed = 4f + i % 3 * 5f;                       // three parallax layers
            float x = (_stars[i].X + time * speed) % Config.ScreenWidth;
            float twinkle = 0.35f + 0.35f * MathF.Sin(time * 2f + i);
            points[i] = new Vertex(x, _stars[i].Y, Palette.White.Fade(twinkle));
        }
        _r.Draw(PrimitiveType.Points, points, null, 2.5f);
    }

    private void DrawPanel(float x, float y, float w, float h, Rgba edge)
    {
        Shapes.Rect(_r, x + 6, y + 8, w, h, Palette.Black.Fade(0.45f));
        Shapes.Rect(_r, x, y, w, h, Palette.Panel.Fade(0.96f));
        Shapes.Rect(_r, x, y, w, 5, edge);
        Shapes.Outline(_r, x, y, w, h, edge);
    }

    private void DrawButtons(GameManager game)
    {
        for (int i = 0; i < game.Menu.Buttons.Count; i++)
        {
            Button button = game.Menu.Buttons[i];
            bool selected = i == game.Menu.Selected;
            float scale = selected ? 1.05f + 0.015f * MathF.Sin(game.Time * 6f) : 1f;
            Transform2D model = Transform2D.Translate(button.Center) * Transform2D.Scale(scale, scale);
            float w = Button.Width, h = Button.Height;

            Shapes.Rect(_r, -w / 2 + 4, -h / 2 + 5, w, h, Palette.Black.Fade(0.5f), model);
            Shapes.VerticalGradient(_r, -w / 2, -h / 2, w, h,
                selected ? Palette.Pink : Rgba.Hex(0x2D3564),
                selected ? Palette.PinkDark : Rgba.Hex(0x1C2245), model);
            BitmapFont.Draw(_r, button.Label, -BitmapFont.Width(button.Label, 3) / 2, -10.5f, 3,
                selected ? Palette.White : Palette.Grey, model);
        }
    }

    private void DrawParticles(GameManager game)
    {
        foreach (Particle p in game.Particles.Items)
        {
            Rgba color = p.Color.Fade(p.Alpha);
            switch (p.Kind)
            {
                case ParticleKind.Dot:
                    _r.Draw(PrimitiveType.Points, new[] { new Vertex(p.Position.X, p.Position.Y, color) }, null, p.Size);
                    break;
                case ParticleKind.Spark:
                    Shapes.Line(_r, p.Position, p.Position - p.Velocity * 0.05f, color);
                    break;
                default:
                    // Rotating, flipping paper: translate * rotate * scale.
                    Transform2D model = Transform2D.Translate(p.Position) * Transform2D.Rotate(p.Angle)
                        * Transform2D.Scale(1f, MathF.Cos(p.Angle * 1.7f));
                    Shapes.Rect(_r, -p.Size / 2, -p.Size / 4, p.Size, p.Size / 2, color, model);
                    break;
            }
        }
    }

    /// <summary>Top-down aircraft. The model matrix supplies translation, rotation and scale.</summary>
    private void DrawAircraft(Transform2D model, float time, Rgba? silhouette = null)
    {
        Rgba body = silhouette ?? Rgba.Hex(0xF4F7FF);
        Rgba wing = silhouette ?? Palette.Pink;
        Rgba tail = silhouette ?? Palette.Orange;

        Shapes.Polygon(_r, wing, model, new(0, -5), new(19, 5), new(19, 9), new(0, 5));
        Shapes.Polygon(_r, wing, model, new(0, -5), new(0, 5), new(-19, 9), new(-19, 5));
        Shapes.Polygon(_r, tail, model, new(0, 8), new(9, 16), new(9, 18), new(0, 15));
        Shapes.Polygon(_r, tail, model, new(0, 8), new(0, 15), new(-9, 18), new(-9, 16));
        Shapes.Ellipse(_r, Vector2.Zero, 5.5f, 17f, body, model);
        if (silhouette != null) return;

        Shapes.Ellipse(_r, new Vector2(0, -4), 3.2f, 5.5f, Palette.BallBlue, model);
        Shapes.Circle(_r, new Vector2(-17, 7), 2.5f, Palette.Gold, model);
        Shapes.Circle(_r, new Vector2(17, 7), 2.5f, Palette.Gold, model);

        // Spinning propeller: rotation about the nose.
        Transform2D prop = model * Transform2D.Translate(0, -17) * Transform2D.Scale(1f, 0.4f)
            * Transform2D.Rotate(time * 25f);
        Shapes.ThickLine(_r, new Vector2(-9, 0), new Vector2(9, 0), 3f, Palette.Grey, prop);
        Shapes.Circle(_r, new Vector2(0, -17), 2.2f, Palette.BallRed, model);
    }

    private void DrawBall(Vector2 position, float radius, Rgba color, float squash)
    {
        float k = squash / 0.15f * 0.18f;
        Transform2D model = Transform2D.Translate(position) * Transform2D.Scale(1f + k, 1f - k);

        Shapes.Ellipse(_r, position + new Vector2(4, radius * 0.8f), radius, radius * 0.45f, Palette.Black.Fade(0.3f));
        Shapes.Circle(_r, Vector2.Zero, radius + 3f, color.Fade(0.28f), model);
        Shapes.Gradient(_r, Vector2.Zero, radius, radius, color.Shade(1.35f), color.Shade(0.65f), model);
        Shapes.Ring(_r, Vector2.Zero, radius, Palette.White.Fade(0.8f), model);
        Shapes.Ellipse(_r, new Vector2(-radius * 0.32f, -radius * 0.38f), radius * 0.3f, radius * 0.2f,
            Palette.White.Fade(0.85f), model);
    }

    // ------------------------------------------------------------------ gameplay

    private void DrawGameplay(GameManager game)
    {
        DrawHud(game);

        if (game.HitFlash > 0f)
        {
            float amount = game.HitFlash * 12f;
            _r.View = Transform2D.Translate(MathF.Sin(game.Time * 70f) * amount, MathF.Cos(game.Time * 90f) * amount);
        }

        DrawStoneBorder();
        _r.Draw(PrimitiveType.Triangles, _wood);
        _r.Draw(PrimitiveType.Lines, _grain);
        DrawTerritory(game);
        DrawTrail(game);

        foreach (Ball ball in game.Balls)
            DrawBall(GameManager.ToScreen(ball.Position), ball.Radius, ball.Color, ball.Squash);

        DrawPlayer(game);
        _r.View = Transform2D.Identity;

        if (game.HitFlash > 0f)
            Shapes.Rect(_r, 0, 0, Config.ScreenWidth, Config.ScreenHeight, Palette.BallRed.Fade(game.HitFlash * 0.5f));

        if (game.State == GameState.Playing) DrawBanners(game);
    }

    private void DrawStoneBorder()
    {
        float s = Config.StoneBorder;
        float x = Config.FieldX - s, y = Config.FieldY - s;
        float w = Config.FieldWidth + 2 * s, h = Config.FieldHeight + 2 * s;
        Shapes.Rect(_r, x - 3, y - 3, w + 6, h + 6, Palette.PinkDark.Shade(0.55f));

        void Stone(float sx, float sy, float sw, float sh, int i)
        {
            float shade = 0.88f + i % 3 * 0.09f;
            Shapes.Rect(_r, sx + 1, sy + 1, sw - 2, sh - 2, Palette.Pink.Shade(shade * 0.75f));
            Shapes.Rect(_r, sx + 3, sy + 3, sw - 7, sh - 7, Palette.Pink.Shade(shade));
            Shapes.Line(_r, new Vector2(sx + 4, sy + 4), new Vector2(sx + sw - 5, sy + 4), Palette.White.Fade(0.55f));
        }

        int across = (int)MathF.Round(w / 44f);
        for (int i = 0; i < across; i++)
        {
            float sw = w / across;
            Stone(x + i * sw, y, sw, s, i);
            Stone(x + i * sw, y + h - s, sw, s, i + 1);
        }

        int down = (int)MathF.Round(Config.FieldHeight / 44f);
        for (int i = 0; i < down; i++)
        {
            float sh = Config.FieldHeight / (float)down;
            Stone(x, y + s + i * sh, s, sh, i + 2);
            Stone(x + w - s, y + s + i * sh, s, sh, i);
        }
    }

    private void DrawTerritory(GameManager game)
    {
        var tiles = new List<Vertex>();
        var edges = new List<Vertex>();
        Grid grid = game.Grid;
        const int size = Config.CellSize;

        for (int row = 0; row < Config.Rows; row++)
        for (int col = 0; col < Config.Columns; col++)
        {
            if (grid.Get(col, row) != Cell.Filled || grid.IsBlock(col, row)) continue;
            float x = Config.FieldX + col * size, y = Config.FieldY + row * size;
            bool checker = (col / 2 + row / 2) % 2 == 0;
            Shapes.AddQuad(tiles, x, y, size, size, Palette.Turquoise.Shade(checker ? 1f : 0.88f));

            void Edge(int dc, int dr, float x1, float y1, float x2, float y2)
            {
                if (grid.Get(col + dc, row + dr) == Cell.Filled) return;
                edges.Add(new Vertex(x1, y1, Palette.Cyan));
                edges.Add(new Vertex(x2, y2, Palette.Cyan));
            }

            Edge(0, -1, x, y, x + size, y);
            Edge(0, 1, x, y + size, x + size, y + size);
            Edge(-1, 0, x, y, x, y + size);
            Edge(1, 0, x + size, y, x + size, y + size);
        }

        _r.Draw(PrimitiveType.Triangles, tiles.ToArray());
        _r.Draw(PrimitiveType.Lines, edges.ToArray());
        DrawBlocks(game);

        // Capture animation: a white wave that spreads out from where the trail closed.
        if (game.CaptureTimer <= 0f) return;
        float elapsed = 1.2f - game.CaptureTimer;
        var flash = new List<Vertex>();
        foreach (int index in game.LastCaptured)
        {
            int col = index % Config.Columns, row = index / Config.Columns;
            float age = elapsed - Vector2.Distance(Grid.CellCenter(col, row), game.CaptureOrigin) / 1800f;
            if (age < 0f || age > 0.5f) continue;
            Shapes.AddQuad(flash, Config.FieldX + col * size, Config.FieldY + row * size, size, size,
                Palette.White.Fade(0.85f * (1f - age * 2f)));
        }
        _r.Draw(PrimitiveType.Triangles, flash.ToArray());
    }

    private void DrawBlocks(GameManager game)
    {
        foreach (BlockRect b in game.Level.Blocks)
        {
            float x = Config.FieldX + b.Col * Config.CellSize, y = Config.FieldY + b.Row * Config.CellSize;
            float w = b.W * Config.CellSize, h = b.H * Config.CellSize;
            Shapes.Rect(_r, x + 6, y + 8, w, h, Palette.Black.Fade(0.4f));
            Shapes.VerticalGradient(_r, x, y, w, h, Palette.Stone.Shade(1.25f), Palette.Stone.Shade(0.7f));
            Shapes.Rect(_r, x + 5, y + 5, w - 10, h - 10, Palette.Stone.Shade(0.95f));
            Shapes.Line(_r, new Vector2(x + 5, y + 5), new Vector2(x + w - 5, y + h - 5), Palette.White.Fade(0.25f));
            Shapes.Line(_r, new Vector2(x + w - 5, y + 5), new Vector2(x + 5, y + h - 5), Palette.White.Fade(0.25f));
            Shapes.Outline(_r, x, y, w, h, Palette.White.Fade(0.8f));
        }
    }

    private void DrawTrail(GameManager game)
    {
        var trail = game.Player.Trail;
        if (trail.Count == 0) return;

        var tiles = new List<Vertex>();
        var strip = new List<Vertex>();
        for (int i = 0; i < trail.Count; i++)
        {
            Vector2 p = GameManager.ToScreen(Grid.CellCenter(trail[i].Col, trail[i].Row));
            float pulse = 0.75f + 0.25f * MathF.Sin(game.Time * 10f - i * 0.4f);
            Shapes.AddQuad(tiles, p.X - 5, p.Y - 5, 10, 10, Palette.Pink.Fade(pulse));
            strip.Add(new Vertex(p.X, p.Y, Palette.White));
        }
        Vector2 nose = GameManager.ToScreen(game.Player.Position);
        strip.Add(new Vertex(nose.X, nose.Y, Palette.Gold));

        _r.Draw(PrimitiveType.Triangles, tiles.ToArray());
        _r.Draw(PrimitiveType.LineStrip, strip.ToArray());
    }

    private void DrawPlayer(GameManager game)
    {
        Player player = game.Player;
        Vector2 p = GameManager.ToScreen(player.Position);

        // Blink while respawning.
        if (game.RespawnTimer > 0f && (int)(game.Time * 12f) % 2 == 0) return;

        if (player.Drawing)
        {
            float pulse = 1f + 0.15f * MathF.Sin(game.Time * 9f);
            Shapes.Circle(_r, p, 24f * pulse, Palette.Gold.Fade(0.22f));
            Shapes.Ring(_r, p, 24f * pulse, Palette.Gold);
        }

        Transform2D shape = Transform2D.Rotate(player.Angle) * Transform2D.Scale(1.15f, 1.15f);

        // Cast shadow: a sheared, flattened copy of the aircraft.
        DrawAircraft(Transform2D.Translate(p.X + 10, p.Y + 14) * Transform2D.Shear(0.45f, 0f)
            * Transform2D.Scale(1f, 0.7f) * shape, game.Time, Palette.Black.Fade(0.28f));

        DrawAircraft(Transform2D.Translate(p) * shape, game.Time);
    }

    private void DrawHud(GameManager game)
    {
        DrawPanel(18, 8, Config.ScreenWidth - 36, 56, Palette.Pink);

        void Item(string label, string value, float x, Rgba color)
        {
            BitmapFont.Draw(_r, label, x, 18, 2, Palette.Grey);
            BitmapFont.Draw(_r, value, x, 38, 3, color);
        }

        Item("SCORE", game.Score.ToString("D6"), 36, Palette.Gold);
        BitmapFont.Draw(_r, "LIVES", 200, 18, 2, Palette.Grey);
        for (int i = 0; i < game.Lives; i++)
            DrawAircraft(Transform2D.Translate(212 + i * 36, 47) * Transform2D.Scale(0.7f, 0.7f), 0f);

        Item("LEVEL", game.LevelNumber + " / " + LevelData.All.Length, 340, Palette.Cyan);
        Item("CAPTURED", ((int)game.Grid.CapturedPercent) + "%", 480, Palette.Turquoise);
        Item("TARGET", game.Level.TargetPercent + "%", 640, Palette.Pink);

        const float barX = 780, barY = 30, barW = 300, barH = 18;
        float fill = Math.Clamp(game.Grid.CapturedPercent / 100f, 0f, 1f);
        Shapes.Rect(_r, barX, barY, barW, barH, Palette.Black.Fade(0.6f));
        Shapes.VerticalGradient(_r, barX, barY, barW * fill, barH, Palette.Cyan, Palette.Turquoise);
        float marker = barX + barW * game.Level.TargetPercent / 100f;
        Shapes.ThickLine(_r, new Vector2(marker, barY - 5), new Vector2(marker, barY + barH + 5), 3, Palette.Pink);
        Shapes.Outline(_r, barX, barY, barW, barH, Palette.Grey);

        string status = game.Player.Drawing ? "DRAWING ON" : "SPACE: DRAW";
        BitmapFont.Draw(_r, status, 1110, 31, 2, game.Player.Drawing ? Palette.Gold : Palette.Grey);
    }

    private void DrawBanners(GameManager game)
    {
        if (game.IntroTimer > 0f)
        {
            float t = Math.Clamp((Config.IntroSeconds - game.IntroTimer) * 4f, 0f, 1f);
            DrawPanel(Mid - 330, 330, 660, 170, Palette.Cyan.Fade(t));
            BitmapFont.Centered(_r, "LEVEL " + game.LevelNumber, Mid, 354, 8, Palette.Gold.Fade(t));
            string enemies = game.Balls.Count == 1 ? "1 ENEMY" : game.Balls.Count + " ENEMIES";
            BitmapFont.Centered(_r, enemies + " - CAPTURE " + game.Level.TargetPercent + "%", Mid, 430, 3,
                Palette.White.Fade(t));
            BitmapFont.Centered(_r, "PRESS SPACE, THEN FLY INTO THE WOOD", Mid, 468, 2, Palette.Grey.Fade(t));
        }
        else if (game.MessageTimer > 0f)
        {
            BitmapFont.Centered(_r, game.Message, Mid, 130, 4, Palette.White.Fade(game.MessageTimer * 2f));
        }
    }

    // ------------------------------------------------------------------ screens

    private void DrawMainMenu(GameManager game)
    {
        float t = game.Time;
        const string title = "SKYCLAIM";
        const float pixel = 15f;
        float x = Mid - BitmapFont.Width(title, pixel) / 2f;
        float y = 90f + MathF.Sin(t * 2f) * 5f;

        BitmapFont.Draw(_r, title, x + 7, y + 7, pixel, Palette.PinkDark);
        BitmapFont.Draw(_r, title, x, y, pixel, Palette.Cyan);

        // Mirrored title below the logo (reflection transformation).
        float axis = y + 7 * pixel + 8f;
        BitmapFont.Draw(_r, title, x, y, pixel, Palette.Cyan.Fade(0.16f),
            Transform2D.ReflectHorizontalAxis(axis));
        BitmapFont.Centered(_r, "CLAIM THE SKY", Mid, 318, 4, Palette.Gold);

        // Decorations: three balls and two aircraft, each at its own speed.
        DrawBall(new Vector2(190 + MathF.Sin(t * 0.9f) * 90, 430 + MathF.Cos(t * 1.3f) * 100), 30, Palette.BallRed, 0);
        DrawBall(new Vector2(1090 + MathF.Sin(t * 1.4f) * 80, 470 + MathF.Cos(t * 0.8f) * 120), 24, Palette.BallBlue, 0);
        DrawBall(new Vector2(280 + MathF.Cos(t * 2.1f) * 60, 660 + MathF.Sin(t * 1.7f) * 40), 18, Palette.BallYellow, 0);
        DrawAircraft(Transform2D.Translate((t * 120f) % 1400f - 60f, 40) * Transform2D.Rotate(MathF.PI / 2f)
            * Transform2D.Scale(1.6f, 1.6f), t);
        DrawAircraft(Transform2D.Translate(1340f - (t * 75f) % 1400f, 730) * Transform2D.Rotate(-MathF.PI / 2f)
            * Transform2D.Scale(2.2f, 2.2f), t);

        BitmapFont.Centered(_r, "ARROWS OR MOUSE TO CHOOSE - ENTER TO SELECT", Mid, 640, 2, Palette.Grey);
        BitmapFont.Centered(_r, "PRESS 3 TO TEST LEVEL 3", Mid, 668, 2, Palette.Grey);
    }

    private void DrawTextScreen(string title, string[] lines)
    {
        DrawPanel(140, 70, 1000, 580, Palette.Pink);
        BitmapFont.Centered(_r, title, Mid, 100, 7, Palette.Cyan);
        for (int i = 0; i < lines.Length; i++)
            BitmapFont.Draw(_r, lines[i], 190, 190 + i * 40, 3, Palette.White);
    }

    private void DrawInstructions() => DrawTextScreen("INSTRUCTIONS", new[]
    {
        "CLAIM TERRITORY FROM THE WOODEN SKY.",
        "TURQUOISE GROUND IS SAFE.",
        "PRESS SPACE, THEN FLY OUT TO DRAW A TRAIL.",
        "RETURN TO SAFE GROUND TO CAPTURE.",
        "AREAS WITH NO BALL IN THEM BECOME YOURS.",
        "A BALL TOUCHING YOUR TRAIL COSTS A LIFE.",
        "YOU CANNOT REVERSE WHILE DRAWING.",
        "SPACE MID-TRAIL CANCELS IT: -50 POINTS.",
        "GREY STONE BLOCKS ARE SOLID OBSTACLES.",
        "REACH THE TARGET ON ALL 4 LEVELS TO WIN.",
        "YOU START WITH 3 LIVES.",
    });

    private void DrawControls() => DrawTextScreen("CONTROLS", new[]
    {
        "ARROW KEYS     MOVE THE AIRCRAFT",
        "SPACE          START OR STOP DRAWING",
        "P OR ESC       PAUSE / RESUME",
        "R              RESTART LEVEL OR GAME",
        "ENTER          SELECT / START GAME",
        "3              JUMP TO LEVEL 3",
        "MOUSE          CLICK ANY BUTTON",
    });

    private void DrawPause()
    {
        Shapes.Rect(_r, 0, 0, Config.ScreenWidth, Config.ScreenHeight, Palette.Black.Fade(0.6f));
        DrawPanel(Mid - 250, 230, 500, 340, Palette.Cyan);
        BitmapFont.Centered(_r, "PAUSED", Mid, 270, 9, Palette.White);
    }

    private void DrawLevelComplete(GameManager game)
    {
        Shapes.Rect(_r, 0, 0, Config.ScreenWidth, Config.ScreenHeight, Palette.Black.Fade(0.62f));
        DrawPanel(Mid - 320, 130, 640, 570, Palette.Gold);
        float scale = 1f + MathF.Max(0f, 0.5f - game.StateTime);   // title zooms in
        BitmapFont.Centered(_r, "LEVEL COMPLETE!", Mid, 160, 6 * scale, Palette.Gold);
        BitmapFont.Centered(_r, "COMPLETED LEVEL: " + game.LevelNumber, Mid, 240, 3, Palette.White);
        BitmapFont.Centered(_r, "SCORE: " + game.Score, Mid, 280, 3, Palette.White);
        BitmapFont.Centered(_r, "CAPTURED: " + (int)game.Grid.CapturedPercent + "%", Mid, 320, 3, Palette.Turquoise);
        BitmapFont.Centered(_r, "LIVES LEFT: " + game.Lives, Mid, 360, 3, Palette.White);
        BitmapFont.Centered(_r, "NEXT UP: LEVEL " + (game.LevelNumber + 1), Mid, 410, 2, Palette.Cyan);
        BitmapFont.Centered(_r, "DO YOU WANT TO CONTINUE?", Mid, 450, 3, Palette.Pink);
    }

    private void DrawVictory(GameManager game)
    {
        float t = game.Time;
        Shapes.Gradient(_r, new Vector2(Mid, 200), 600, 300, Palette.Gold.Fade(0.25f), Palette.Gold.Fade(0f));
        float scale = MathF.Min(1f, game.StateTime * 2f) * (1f + 0.05f * MathF.Sin(t * 4f));
        BitmapFont.Centered(_r, "YOU WIN!", Mid, 150 - 45 * scale, 14 * scale, Palette.Gold);

        DrawPanel(Mid - 320, 270, 640, 250, Palette.Cyan);
        BitmapFont.Centered(_r, "FINAL SCORE: " + game.Score, Mid, 300, 4, Palette.White);
        BitmapFont.Centered(_r, "TOTAL CAPTURED: " + game.TotalCapturedCells + " TILES", Mid, 360, 3,
            Palette.Turquoise);
        BitmapFont.Centered(_r, "AVERAGE CAPTURE: " + (int)game.AverageCapturedPercent + "%", Mid, 405, 3,
            Palette.Turquoise);
        BitmapFont.Centered(_r, "HIGHEST LEVEL COMPLETED: " + game.HighestCompleted, Mid, 460, 3, Palette.Pink);

        DrawAircraft(Transform2D.Translate(Mid + MathF.Cos(t * 1.5f) * 480, 380 + MathF.Sin(t * 1.5f) * 250)
            * Transform2D.Rotate(t * 1.5f + MathF.PI) * Transform2D.Scale(2f, 2f), t);
    }

    private void DrawGameOver(GameManager game)
    {
        float t = game.Time;
        float pulse = 0.2f + 0.08f * MathF.Sin(t * 3f);
        Shapes.VerticalGradient(_r, 0, 0, Config.ScreenWidth, Config.ScreenHeight,
            Palette.Black.Fade(0.4f), Palette.BallRed.Fade(pulse));

        for (int i = 0; i < 4; i++)                       // expanding shock rings
        {
            float phase = (t * 0.35f + i * 0.25f) % 1f;
            Shapes.Ring(_r, new Vector2(Mid, 170), 40 + phase * 560, Palette.BallRed.Fade(1f - phase));
        }

        float drop = MathF.Min(1f, game.StateTime * 1.8f);
        float jitter = MathF.Sin(t * 45f) * MathF.Max(0f, 1.2f - game.StateTime) * 12f;
        BitmapFont.Centered(_r, "GAME OVER", Mid + jitter, -100 + 220 * drop, 13, Palette.BallRed);

        DrawPanel(Mid - 300, 280, 600, 200, Palette.BallRed);
        BitmapFont.Centered(_r, "FINAL SCORE: " + game.Score, Mid, 312, 4, Palette.White);
        BitmapFont.Centered(_r, "HIGHEST LEVEL REACHED: " + game.HighestReached, Mid, 375, 3, Palette.Gold);
        BitmapFont.Centered(_r, "FINAL CAPTURE: " + (int)game.Grid.CapturedPercent + "%", Mid, 425, 3,
            Palette.Turquoise);
    }
}
