using System.Numerics;

namespace SkyClaim;

/// <summary>Headless checks of the game rules: dotnet run -- --selftest</summary>
public static class SelfTest
{
    private static int _failures;
    private const float Step = 1f / 60f;

    private static void Check(bool condition, string name)
    {
        Console.WriteLine((condition ? "PASS  " : "FAIL  ") + name);
        if (!condition) _failures++;
    }

    public static int Run()
    {
        _failures = 0;
        FloodFill();
        Enemies();
        PlayerRules();
        LivesAndGameOver();
        LevelProgression();
        Console.WriteLine(_failures == 0 ? "All checks passed." : $"{_failures} check(s) FAILED.");
        return _failures == 0 ? 0 : 1;
    }

    private static void FloodFill()
    {
        var grid = new Grid();
        Check(grid.CapturedCount == 0 && grid.InteriorTotal == 96 * 52, "new grid has nothing captured");

        for (int r = 2; r <= 53; r++) grid.AddTrail(50, r);
        grid.CompleteCapture(new[] { Grid.CellCenter(10, 10) });
        Check(grid.CapturedCount == 52 * 48, "side without an enemy is captured");
        Check(grid.Get(10, 10) == Cell.Empty && grid.Get(70, 10) == Cell.Filled, "enemy side stays open");

        grid.Reset();
        for (int r = 2; r <= 53; r++) grid.AddTrail(50, r);
        grid.CompleteCapture(new[] { Grid.CellCenter(10, 10), Grid.CellCenter(70, 10) });
        Check(grid.CapturedCount == 52, "enemies on both sides: only the trail is captured");
    }

    private static void Enemies()
    {
        var random = new Random(7);
        foreach (LevelData level in LevelData.All)
        {
            var grid = new Grid();
            grid.Reset(level.Blocks);
            List<Ball> balls = Ball.Spawn(level, grid, random);
            Check(balls.Count == level.BallSpeeds.Length &&
                  balls.Select(b => b.Speed).SequenceEqual(level.BallSpeeds),
                  $"level {level.Number} enemy count and speeds");

            bool valid = true;
            float[] travelled = new float[balls.Count];
            for (int frame = 0; frame < 3600; frame++)
            {
                for (int i = 0; i < balls.Count; i++)
                {
                    Vector2 before = balls[i].Position;
                    balls[i].Update(Step, grid);
                    travelled[i] += Vector2.Distance(before, balls[i].Position);
                    if (grid.CircleTouches(balls[i].Position, balls[i].Radius, Cell.Filled)) valid = false;
                }
                for (int i = 0; i < balls.Count; i++)
                for (int j = i + 1; j < balls.Count; j++)
                    Ball.Collide(balls[i], balls[j]);
            }
            Check(valid, $"level {level.Number} enemies never enter captured cells (60 s)");
            Check(travelled.Select((d, i) => d > level.BallSpeeds[i] * 45f).All(x => x),
                  $"level {level.Number} enemies keep moving");
        }

        var open = new Grid();
        var slow = new Ball(new Vector2(300, 300), new Vector2(1, 1), 110f, 14f, Palette.BallRed);
        var fast = new Ball(new Vector2(300, 300), new Vector2(1, 1), 110f, 14f, Palette.BallRed);
        for (int i = 0; i < 30; i++) slow.Update(1f / 30f, open);
        for (int i = 0; i < 144; i++) fast.Update(1f / 144f, open);
        Check(Vector2.Distance(slow.Position, fast.Position) < 0.5f, "movement is frame-rate independent");
    }

    private static void Advance(GameManager game, float seconds, Input input)
    {
        for (float t = 0; t < seconds; t += Step)
        {
            game.Update(Step, input);
            input.Space = false;
            input.Pressed = Direction.None;
        }
    }

    /// <summary>Stops the enemies and lines them up on the left so tests are repeatable.</summary>
    private static void Park(GameManager game)
    {
        for (int i = 0; i < game.Balls.Count; i++)
        {
            game.Balls[i].Velocity = Vector2.Zero;
            game.Balls[i].Position = new Vector2(100, 120 + i * 120);
        }
    }

    private static void PlayerRules()
    {
        var game = new GameManager();
        game.StartNewGame(1);
        Park(game);
        var input = new Input { Held = Direction.Down };
        Advance(game, 2.5f, input);
        Check(game.Player.Row == 1 && game.Player.Trail.Count == 0, "cannot leave safe ground without Space");

        input.Space = true;
        Advance(game, 0.5f, input);
        int length = game.Player.Trail.Count;
        Check(length > 0, "Space then arrow draws a trail");

        input.Held = Direction.Up;
        Advance(game, 0.2f, input);
        Check(game.Player.Trail.Count > length && game.Player.Heading == Direction.Down,
              "reversing while drawing is ignored");

        input.Space = true;
        input.Held = Direction.None;
        Advance(game, 0.1f, input);
        Check(game.Player.Trail.Count == 0 && game.Player.Row == 1 && game.Grid.CapturedCount == 0 &&
              game.Lives == 3, "Space cancels the trail without losing a life");
    }

    private static void LivesAndGameOver()
    {
        var game = new GameManager();
        game.StartNewGame(1);
        Park(game);
        var input = new Input();
        Advance(game, Config.IntroSeconds + 0.1f, input);

        for (int life = 3; life > 0; life--)
        {
            input.Space = true;
            input.Held = Direction.Down;
            game.Balls[0].Position = new Vector2(100, 120);
            Advance(game, 0.8f, input);
            game.Balls[0].Position = Grid.CellCenter(game.Player.Trail[0].Col, game.Player.Trail[0].Row);
            input.Held = Direction.None;
            Advance(game, Step, input);
            Check(game.Lives == life - 1 && game.Player.Trail.Count == 0 &&
                  game.Grid.Get(50, 2) == Cell.Empty, $"trail hit costs a life ({life - 1} left)");
            game.Balls[0].Position = new Vector2(100, 120);
            Advance(game, Config.RespawnSeconds + 0.1f, input);
        }
        Check(game.State == GameState.GameOver, "no lives left shows Game Over");
    }

    private static void LevelProgression()
    {
        var game = new GameManager();
        game.StartNewGame(1);
        int[] columns = { 35, 30, 18, 12 };

        for (int level = 1; level <= 4; level++)
        {
            Park(game);
            var input = new Input();
            Advance(game, Config.IntroSeconds + 0.1f, input);
            game.Player.Reset(columns[level - 1], 1);
            int scoreBefore = game.Score;
            input.Space = true;
            input.Held = Direction.Down;
            Advance(game, 4.5f, input);

            GameState expected = level == 4 ? GameState.Victory : GameState.LevelComplete;
            Check(game.State == expected && game.Score > scoreBefore, $"level {level} can be completed");
            if (level == 4) break;

            int score = game.Score, lives = game.Lives;
            game.NextLevel();
            Check(game.LevelNumber == level + 1 && game.Score == score && game.Lives == lives &&
                  game.Grid.CapturedCount == 0 && game.Balls.Count == level + 1,
                  $"level {level + 1} keeps score and lives, resets the arena");
        }

        game.RestartLevel();
        Check(game.Balls.Count == 4 && game.State == GameState.Playing, "restart does not duplicate enemies");
    }
}
