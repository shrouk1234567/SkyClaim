namespace SkyClaim;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // "dotnet run -- --selftest" checks the game rules without opening a window.
        if (args.Contains("--selftest"))
            return SelfTest.Run();

        using var window = new SkyClaimWindow();
        window.Run();
        return 0;
    }
}
