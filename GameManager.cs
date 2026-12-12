using System.Numerics;

namespace SkyClaim;

public enum GameState { MainMenu, Instructions, Controls, Playing, Paused, LevelComplete, Victory, GameOver }

/// <summary>Rules, levels, score, lives and state transitions. Contains no OpenGL code.</summary>
public sealed class GameManager
{
    private readonly Random _random = new();
    private int _scoreAtLevelStart;
    private int _livesAtLevelStart;
    private float _effectTimer;
    private float _confettiTimer;
    private readonly int[] _levelCells = new int[LevelData.All.Length];
    private readonly float[] _levelPercents = new float[LevelData.All.Length];

    public Grid Grid { get; } = new();
    public Player Player { get; } = new();
    public List<Ball> Balls { get; private set; } = new();
    public ParticleSystem Particles { get; } = new();
    public Menu Menu { get; } = new();

    public GameState State { get; private set; }
    public int LevelNumber { get; private set; } = 1;
    public LevelData Level => LevelData.All[LevelNumber - 1];
    public int Score { get; private set; }
    public int Lives { get; private set; } = Config.StartingLives;
    public int HighestReached { get; private set; } = 1;
    public int HighestCompleted { get; private set; }
    public bool ExitRequested { get; private set; }

    // Animation timers read by the Scene.
    public float Time { get; private set; }
    public float StateTime { get; private set; }
    public float Fade { get; private set; }
    public float IntroTimer { get; private set; }
    public float RespawnTimer { get; private set; }
    public float HitFlash { get; private set; }
    public float CaptureTimer { get; private set; }
    public List<int> LastCaptured { get; private set; } = new();
    public Vector2 CaptureOrigin { get; private set; }
    public string Message { get; private set; } = "";
    public float MessageTimer { get; private set; }

    public int TotalCapturedCells => _levelCells.Sum();

    public float AverageCapturedPercent
    {
        get
        {
            var done = _levelPercents.Where(p => p > 0f).ToList();
            return done.Count == 0 ? 0f : done.Average();
        }
    }

    public GameManager() => GoToMainMenu();

    public static Vector2 ToScreen(Vector2 field) => field + new Vector2(Config.FieldX, Config.FieldY);

    // ---------------------------------------------------------------- state changes

    private void ChangeState(GameState state)
    {
        State = state;
        StateTime = 0f;
        Fade = 1f;
        _effectTimer = 0f;
        _confettiTimer = 0f;

        const float mid = Config.ScreenWidth / 2f;
        switch (state)
        {
            case GameState.MainMenu:
                Menu.Set(
                    new Button("START GAME", mid, 400, () => StartNewGame(1)),
                    new Button("INSTRUCTIONS", mid, 462, () => ChangeState(GameState.Instructions)),
                    new Button("CONTROLS", mid, 524, () => ChangeState(GameState.Controls)),
                    new Button("EXIT", mid, 586, () => ExitRequested = true));
                break;
            case GameState.Instructions:
            case GameState.Controls:
                Menu.Set(new Button("BACK", mid, 690, GoToMainMenu));
                break;
            case GameState.Paused:
                Menu.Set(
                    new Button("RESUME", mid, 390, Resume),
                    new Button("RESTART LEVEL", mid, 452, RestartLevel),
                    new Button("MAIN MENU", mid, 514, GoToMainMenu));
                break;
            case GameState.LevelComplete:
                Menu.Set(
                    new Button("NEXT LEVEL", mid, 520, NextLevel),
                    new Button("REPLAY LEVEL", mid, 582, RestartLevel),
                    new Button("MAIN MENU", mid, 644, GoToMainMenu));
                break;
            case GameState.Victory:
                Menu.Set(
                    new Button("PLAY AGAIN", mid, 580, () => StartNewGame(1)),
                    new Button("MAIN MENU", mid, 642, GoToMainMenu));
                break;
            case GameState.GameOver:
                Menu.Set(
                    new Button("TRY AGAIN", mid, 560, () => StartNewGame(1)),
                    new Button("MAIN MENU", mid, 622, GoToMainMenu));
                break;
            default:
                Menu.Set();
                break;
        }
    }

    public void GoToMainMenu()
    {
        Particles.Clear();
        ChangeState(GameState.MainMenu);
    }

    public void StartNewGame(int level)
    {
        Score = 0;
        Lives = Config.StartingLives;
        HighestReached = level;
        HighestCompleted = 0;
        Array.Clear(_levelCells);
        Array.Clear(_levelPercents);
        LoadLevel(level);
    }

    /// <summary>Resets everything that belongs to one level. Score and lives carry over.</summary>
    private void LoadLevel(int number)
    {
        LevelNumber = number;
        HighestReached = Math.Max(HighestReached, number);
        _scoreAtLevelStart = Score;
        _livesAtLevelStart = Lives;

        Grid.Reset(Level.Blocks);
        Player.Reset(Config.Columns / 2, Config.SafeBorderCells - 1);
        Balls = Ball.Spawn(Level, Grid, _random);   // a new list: never duplicates enemies
        Particles.Clear();
        LastCaptured = new List<int>();
        CaptureTimer = RespawnTimer = HitFlash = MessageTimer = 0f;
        IntroTimer = Config.IntroSeconds;
        ChangeState(GameState.Playing);
    }

    public void RestartLevel()
    {
        Score = _scoreAtLevelStart;
        Lives = _livesAtLevelStart;
        _levelCells[LevelNumber - 1] = 0;
        _levelPercents[LevelNumber - 1] = 0f;
        LoadLevel(LevelNumber);
    }

    public void NextLevel()
    {
        if (LevelNumber < LevelData.All.Length) LoadLevel(LevelNumber + 1);
    }

    private void Pause() => ChangeState(GameState.Paused);

    private void Resume() => ChangeState(GameState.Playing);

    public void OnFocusLost()
    {
        if (State == GameState.Playing) Pause();
    }

    // ---------------------------------------------------------------- update

    public void Update(float dt, Input input)
    {
        dt = Math.Clamp(dt, 0f, 0.05f);      // a stalled frame must not teleport anything
        Time += dt;
        StateTime += dt;
        Fade = MathF.Max(0f, Fade - dt * 3f);

        if (State != GameState.Paused)
        {
            Particles.Update(dt);
            HitFlash = MathF.Max(0f, HitFlash - dt);
            CaptureTimer = MathF.Max(0f, CaptureTimer - dt);
            MessageTimer = MathF.Max(0f, MessageTimer - dt);
        }

        if (input.Level3) { StartNewGame(3); return; }

        switch (State)
        {
            case GameState.Playing:
                if (input.Pause || input.Back) Pause();
                else if (input.Restart) RestartLevel();
                else UpdatePlaying(dt, input);
                break;

            case GameState.Paused:
                if (input.Pause || input.Back) Resume();
                else if (input.Restart) RestartLevel();
                else Menu.Update(input);
                break;

            case GameState.Instructions:
            case GameState.Controls:
                if (input.Back) GoToMainMenu();
                else Menu.Update(input);
                break;

            case GameState.LevelComplete:
                if (StateTime < 0.6f) break;          // ignore keys still held from play
                if (input.Restart) RestartLevel();
                else Menu.Update(input);
                break;

            case GameState.Victory:
                UpdateVictoryEffects(dt);
                if (StateTime < 0.6f) break;
                if (input.Restart) StartNewGame(1);
                else Menu.Update(input);
                break;

            case GameState.GameOver:
                UpdateGameOverEffects(dt);
                if (StateTime < 0.6f) break;
                if (input.Restart) StartNewGame(1);
                else Menu.Update(input);
                break;

            default:
                Menu.Update(input);
                break;
        }
    }

    private void UpdatePlaying(float dt, Input input)
    {
        if (IntroTimer > 0f) { IntroTimer -= dt; return; }

        PlayerEvent playerEvent = PlayerEvent.None;
        if (RespawnTimer > 0f)
        {
            RespawnTimer -= dt;
        }
        else
        {
            if (input.Space) ToggleDrawing();
            playerEvent = Player.Update(dt, Grid, input.Held, input.Pressed);
            if (playerEvent == PlayerEvent.Blocked) Say("TRAIL BLOCKED - TURN OR PRESS SPACE", 0.5f);
        }

        bool hit = false;
        foreach (Ball ball in Balls)
        {
            if (ball.Update(dt, Grid)) hit = true;
            if (Player.IsExposed(Grid) &&
                Vector2.Distance(ball.Position, Player.Position) < ball.Radius + Config.PlayerHitRadius)
                hit = true;
        }

        for (int i = 0; i < Balls.Count; i++)
        for (int j = i + 1; j < Balls.Count; j++)
            Ball.Collide(Balls[i], Balls[j]);

        if (hit) LoseLife();
        else if (playerEvent == PlayerEvent.CaptureReady) Capture();
    }

    private void ToggleDrawing()
    {
        if (Player.IsExposed(Grid))
        {
            Grid.ClearTrail();
            Player.ReturnToAnchor();
            Score = Math.Max(0, Score - Config.CancelPenalty);
            Say("TRAIL CANCELLED  -" + Config.CancelPenalty, 1.2f);
        }
        else
        {
            Player.Drawing = !Player.Drawing;
        }
    }

    private void Say(string text, float seconds)
    {
        Message = text;
        MessageTimer = seconds;
    }

    private void LoseLife()
    {
        Particles.Burst(ToScreen(Player.Position), Palette.Orange, 60, 280f);
        foreach (var (c, r) in Player.Trail.Where((_, i) => i % 3 == 0))
            Particles.Burst(ToScreen(Grid.CellCenter(c, r)), Palette.Pink, 3, 90f, ParticleKind.Dot);

        Grid.ClearTrail();
        Player.ReturnToAnchor();
        Lives = Math.Max(0, Lives - 1);
        HitFlash = 0.7f;
        RespawnTimer = Config.RespawnSeconds;

        if (Lives == 0) ChangeState(GameState.GameOver);
        else Say("LIFE LOST!", Config.RespawnSeconds);
    }

    private void Capture()
    {
        CaptureOrigin = Player.Position;
        LastCaptured = Grid.CompleteCapture(Balls.Select(b => b.Position));
        Player.FinishCapture();
        foreach (Ball ball in Balls) ball.EnsureValid(Grid);

        int points = LastCaptured.Count * 10 * LevelNumber;
        if (LastCaptured.Count >= Grid.InteriorTotal / 10) points += 500;
        Score += points;
        CaptureTimer = 1.2f;
        Say("+" + points, 1.2f);

        for (int i = 0; i < LastCaptured.Count; i += 40)
        {
            int index = LastCaptured[i];
            Particles.Burst(ToScreen(Grid.CellCenter(index % Config.Columns, index / Config.Columns)),
                Palette.Cyan, 2, 70f, ParticleKind.Dot);
        }

        // Integer comparison avoids rounding trouble exactly at the target.
        if (Grid.CapturedCount * 100 >= Level.TargetPercent * Grid.InteriorTotal) CompleteLevel();
    }

    private void CompleteLevel()
    {
        Score += Lives * 500;
        HighestCompleted = Math.Max(HighestCompleted, LevelNumber);
        _levelCells[LevelNumber - 1] = Grid.CapturedCount;
        _levelPercents[LevelNumber - 1] = Grid.CapturedPercent;
        ChangeState(LevelNumber == LevelData.All.Length ? GameState.Victory : GameState.LevelComplete);
    }

    private void UpdateVictoryEffects(float dt)
    {
        _confettiTimer -= dt;
        while (_confettiTimer <= 0f)
        {
            _confettiTimer += 1f / 150f;      // 150 pieces per second at any frame rate
            Particles.Confetti();
        }

        _effectTimer -= dt;
        if (_effectTimer > 0f) return;
        _effectTimer = 0.55f;
        Rgba[] colors = { Palette.Gold, Palette.Pink, Palette.Cyan, Palette.Green };
        Particles.Burst(Particles.RandomSkyPoint(), colors[_random.Next(colors.Length)], 70, 260f);
    }

    private void UpdateGameOverEffects(float dt)
    {
        _effectTimer -= dt;
        while (_effectTimer <= 0f)
        {
            _effectTimer += 0.02f;
            Particles.Ember();
        }
    }
}
