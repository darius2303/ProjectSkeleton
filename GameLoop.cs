using System.Diagnostics;
using Silk.NET.SDL;

namespace TheAdventure;

public sealed class GameLoop
{
    private readonly CryptCrawlGame _game;
    private readonly JsonFileStore<HighScoreData> _highScoreStore;
    private readonly Sdl _sdl;
    private readonly IntPtr _window;
    private string _lastTitle = string.Empty;

    public GameLoop(
        Sdl sdl,
        IntPtr window,
        CryptCrawlGame game,
        SdlGameRenderer renderer,
        JsonFileStore<HighScoreData> highScoreStore)
    {
        _sdl = sdl;
        _window = window;
        _game = game;
        Renderer = renderer;
        _highScoreStore = highScoreStore;
    }

    private SdlGameRenderer Renderer { get; }

    public void Run()
    {
        var timer = Stopwatch.StartNew();
        var ev = new Event();
        var running = true;
        var lastSavedHighScore = _game.HighScore;

        while (running)
        {
            var input = PlayerInput.None;

            while (_sdl.PollEvent(ref ev) != 0)
            {
                if (ev.Type == (uint)EventType.Quit)
                {
                    running = false;
                    continue;
                }

                if (ev.Type == (uint)EventType.Keydown && ev.Key.Repeat == 0)
                {
                    input = PlayerInput.FromKey((KeyCode)ev.Key.Keysym.Scancode);
                }
            }

            if (input.Command == PlayerCommand.Quit)
            {
                running = false;
            }
            else
            {
                _game.Update(input);
            }

            if (_game.HighScore > lastSavedHighScore)
            {
                lastSavedHighScore = _game.HighScore;
                _highScoreStore.SaveAsync(new HighScoreData(lastSavedHighScore)).GetAwaiter().GetResult();
            }

            Renderer.Render(_game.Snapshot);
            UpdateWindowTitle();

            var elapsed = timer.Elapsed;
            if (elapsed.TotalMilliseconds < 16)
            {
                _sdl.Delay((uint)(16 - (int)elapsed.TotalMilliseconds));
            }

            timer.Restart();
        }

        _highScoreStore.SaveAsync(new HighScoreData(_game.HighScore)).GetAwaiter().GetResult();
    }

    private unsafe void UpdateWindowTitle()
    {
        var status = _game.Snapshot.Status switch
        {
            GameStatus.Running => "WASD/Arrows: move | R: restart | Esc: quit",
            GameStatus.LevelCleared => "Gate opened. Space/Enter: next level | R: restart",
            GameStatus.Won => "You escaped the whole crypt. R: play again | Esc: quit",
            GameStatus.Lost => "You fell in the crypt. R: retry | Esc: quit",
            _ => string.Empty
        };

        var title =
            $"Crypt Crawl | Level {_game.Snapshot.LevelNumber}/{_game.Snapshot.TotalLevels}: {_game.Snapshot.LevelName} | HP {_game.Snapshot.Player.Health} | Gold {_game.Snapshot.Inventory.Gold} | Score {_game.Score} | Best {_game.HighScore} | {status}";

        if (title == _lastTitle)
        {
            return;
        }

        _sdl.SetWindowTitle((Window*)_window, title);
        _lastTitle = title;
    }
}
