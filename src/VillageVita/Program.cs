using Village;

internal static class Program
{
    private static int Main()
    {
        try
        {
            Game.Run(new Machine("/app0:/village.bin", "/ux0:/data/village-start.txt", 960, 544, 2, 0,
                "Stick: walk   Cross: sprint   Square: lantern   Triangle: weather   L R: hour   Select: real sky   Start: quit", Console.WriteLine));
            Console.WriteLine("DONE the player left");
            return 0;
        }
        catch (Exception error)
        {
            Console.WriteLine($"FAIL {error}");
            return 1;
        }
    }
}
