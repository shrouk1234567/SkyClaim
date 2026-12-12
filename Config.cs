namespace SkyClaim;

/// <summary>Layout and tuning constants. All sizes are in virtual pixels.</summary>
public static class Config
{
    public const int ScreenWidth = 1280;
    public const int ScreenHeight = 800;

    public const int CellSize = 12;
    public const int Columns = 100;
    public const int Rows = 56;
    public const int SafeBorderCells = 2;

    public const int FieldX = 40;
    public const int FieldY = 98;
    public const int FieldWidth = Columns * CellSize;
    public const int FieldHeight = Rows * CellSize;
    public const int StoneBorder = 22;

    public const float PlayerSpeed = 190f;
    public const float PlayerHitRadius = 11f;
    public const int StartingLives = 3;
    public const float IntroSeconds = 1.6f;
    public const float RespawnSeconds = 1.2f;
    public const int CancelPenalty = 50;
}
