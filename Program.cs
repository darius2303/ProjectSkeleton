using Silk.NET.SDL;

namespace TheAdventure;

public static class Program
{
    public static void Main()
    {
        var highScoreStore = new JsonFileStore<HighScoreData>(
            Path.Combine(AppContext.BaseDirectory, "crypt-crawl-save.json"));
        var highScore = highScoreStore.LoadAsync(new HighScoreData(0)).GetAwaiter().GetResult();

        using var context = new SdlContext();
        var sdl = new Sdl(context);
        if (sdl.Init(Sdl.InitVideo | Sdl.InitEvents | Sdl.InitTimer) < 0)
        {
            throw new InvalidOperationException("Failed to initialize SDL.");
        }

        IntPtr window;
        unsafe
        {
            window = (IntPtr)sdl.CreateWindow(
                "Crypt Crawl",
                Sdl.WindowposCentered,
                Sdl.WindowposCentered,
                800,
                800,
                (uint)WindowFlags.Resizable | (uint)WindowFlags.AllowHighdpi);
        }

        if (window == IntPtr.Zero)
        {
            throw CreateSdlException(sdl, "Failed to create the SDL window.");
        }

        IntPtr renderer;
        unsafe
        {
            renderer = (IntPtr)sdl.CreateRenderer((Window*)window, -1, (uint)RendererFlags.Accelerated);
            sdl.RenderSetVSync((Renderer*)renderer, 1);
        }

        if (renderer == IntPtr.Zero)
        {
            unsafe
            {
                sdl.DestroyWindow((Window*)window);
            }

            throw CreateSdlException(sdl, "Failed to create the SDL renderer.");
        }

        try
        {
            var game = new CryptCrawlGame(highScore.BestScore);
            var renderer2D = new SdlGameRenderer(sdl, renderer);
            var loop = new GameLoop(sdl, window, game, renderer2D, highScoreStore);

            loop.Run();
        }
        finally
        {
            unsafe
            {
                sdl.DestroyRenderer((Renderer*)renderer);
                sdl.DestroyWindow((Window*)window);
            }

            sdl.Quit();
        }
    }

    private static Exception CreateSdlException(Sdl sdl, string fallbackMessage)
    {
        return (Exception?)sdl.GetErrorAsException() ?? new InvalidOperationException(fallbackMessage);
    }
}
