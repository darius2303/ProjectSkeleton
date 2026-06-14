using Silk.NET.SDL;

namespace TheAdventure;

public sealed class SdlGameRenderer
{
    private const int Padding = 28;
    private readonly Sdl _sdl;

    public SdlGameRenderer(Sdl sdl, IntPtr renderer)
    {
        _sdl = sdl;
        Renderer = renderer;
    }

    public IntPtr Renderer { get; }

    public unsafe void Render(GameSnapshot snapshot)
    {
        var renderer = (Renderer*)Renderer;
        var palette = ThemePalette.For(snapshot.Map.Level.Theme);
        _sdl.SetRenderDrawColor(renderer, palette.Background.R, palette.Background.G, palette.Background.B, 255);
        _sdl.RenderClear(renderer);

        var width = 0;
        var height = 0;
        _sdl.GetRendererOutputSize(renderer, ref width, ref height);

        var tileSize = Math.Max(
            16,
            Math.Min((width - (Padding * 2)) / snapshot.Map.Width, (height - (Padding * 2)) / snapshot.Map.Height));
        var originX = (width - (tileSize * snapshot.Map.Width)) / 2;
        var originY = (height - (tileSize * snapshot.Map.Height)) / 2;

        DrawDungeon(snapshot, renderer, originX, originY, tileSize);
        DrawItems(snapshot, renderer, originX, originY, tileSize);

        foreach (var monster in snapshot.Monsters)
        {
            DrawSlime(renderer, monster.Position, originX, originY, tileSize, snapshot.Map.Level.Theme);
        }

        DrawHero(renderer, snapshot.Player.Position, originX, originY, tileSize);
        DrawHealth(renderer, snapshot.Player.Health, originX, Math.Max(6, originY - Scale(8, tileSize)), tileSize);
        DrawLevelProgress(renderer, snapshot, originX, originY, tileSize);
        DrawStatusBorder(snapshot, renderer, originX, originY, tileSize);
        DrawOverlay(renderer, snapshot, width, height);

        _sdl.RenderPresent(renderer);
    }

    private unsafe void DrawDungeon(GameSnapshot snapshot, Renderer* renderer, int originX, int originY, int tileSize)
    {
        var palette = ThemePalette.For(snapshot.Map.Level.Theme);

        for (var y = 0; y < snapshot.Map.Height; y++)
        {
            for (var x = 0; x < snapshot.Map.Width; x++)
            {
                var point = new GridPoint(x, y);
                switch (snapshot.Map[point])
                {
                    case TileKind.Wall:
                        DrawWall(renderer, point, originX, originY, tileSize, palette);
                        break;
                    case TileKind.Trap:
                        DrawFloor(renderer, point, originX, originY, tileSize, palette);
                        DrawTrap(renderer, point, originX, originY, tileSize, palette);
                        break;
                    case TileKind.Exit:
                        DrawFloor(renderer, point, originX, originY, tileSize, palette);
                        DrawExit(renderer, point, originX, originY, tileSize, snapshot.Inventory.HasKey, palette);
                        break;
                    default:
                        DrawFloor(renderer, point, originX, originY, tileSize, palette);
                        break;
                }
            }
        }
    }

    private unsafe void DrawFloor(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize, ThemePalette palette)
    {
        FillTile(renderer, point, originX, originY, tileSize, palette.Floor, 1);

        var shade = ((point.X * 17) + (point.Y * 31)) % 3;
        var accent = shade == 0 ? palette.FloorLight : palette.FloorDark;
        FillCell(renderer, point, originX, originY, tileSize, 1, 1, 14, 1, accent);
        FillCell(renderer, point, originX, originY, tileSize, 1, 14, 14, 1, palette.FloorDark);

        if (shade != 1)
        {
            FillCell(renderer, point, originX, originY, tileSize, 3, 5 + shade, 5, 1, palette.FloorLight);
            FillCell(renderer, point, originX, originY, tileSize, 10, 10 - shade, 3, 1, palette.FloorDark);
        }
    }

    private unsafe void DrawWall(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize, ThemePalette palette)
    {
        FillTile(renderer, point, originX, originY, tileSize, palette.Wall, 1);
        FillCell(renderer, point, originX, originY, tileSize, 1, 1, 14, 2, palette.WallLight);
        FillCell(renderer, point, originX, originY, tileSize, 1, 7, 14, 1, palette.WallDark);
        FillCell(renderer, point, originX, originY, tileSize, 1, 13, 14, 1, palette.WallDark);

        var split = point.Y % 2 == 0 ? 8 : 5;
        FillCell(renderer, point, originX, originY, tileSize, split, 2, 1, 5, palette.WallDark);
        FillCell(renderer, point, originX, originY, tileSize, 16 - split, 8, 1, 5, palette.WallDark);
        FillCell(renderer, point, originX, originY, tileSize, 2, 3, 3, 2, palette.WallLight);
    }

    private unsafe void DrawExit(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize, bool isOpen, ThemePalette palette)
    {
        var outer = isOpen ? palette.Portal : palette.PortalClosed;
        var inner = isOpen ? palette.PortalLight : palette.PortalDark;

        FillCell(renderer, point, originX, originY, tileSize, 3, 2, 10, 13, new Rgba(12, 18, 27, 255));
        FillCell(renderer, point, originX, originY, tileSize, 4, 1, 8, 2, outer);
        FillCell(renderer, point, originX, originY, tileSize, 3, 3, 2, 12, outer);
        FillCell(renderer, point, originX, originY, tileSize, 11, 3, 2, 12, outer);
        FillCell(renderer, point, originX, originY, tileSize, 5, 4, 6, 9, inner);

        if (isOpen)
        {
            FillCell(renderer, point, originX, originY, tileSize, 7, 3, 2, 11, new Rgba(218, 255, 245, 255));
        }
        else
        {
            FillCell(renderer, point, originX, originY, tileSize, 6, 7, 4, 2, new Rgba(13, 24, 32, 255));
        }
    }

    private unsafe void DrawTrap(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize, ThemePalette palette)
    {
        var metal = palette.Trap;
        var shine = palette.TrapLight;
        FillCell(renderer, point, originX, originY, tileSize, 2, 12, 12, 2, new Rgba(13, 15, 22, 255));
        FillCell(renderer, point, originX, originY, tileSize, 3, 9, 2, 4, metal);
        FillCell(renderer, point, originX, originY, tileSize, 4, 7, 1, 2, shine);
        FillCell(renderer, point, originX, originY, tileSize, 7, 8, 2, 5, metal);
        FillCell(renderer, point, originX, originY, tileSize, 8, 6, 1, 2, shine);
        FillCell(renderer, point, originX, originY, tileSize, 11, 9, 2, 4, metal);
        FillCell(renderer, point, originX, originY, tileSize, 12, 7, 1, 2, shine);
    }

    private unsafe void DrawItems(GameSnapshot snapshot, Renderer* renderer, int originX, int originY, int tileSize)
    {
        foreach (var item in snapshot.Items)
        {
            switch (item.Kind)
            {
                case ItemKind.Gold:
                    DrawGold(renderer, item.Position, originX, originY, tileSize);
                    break;
                case ItemKind.Potion:
                    DrawPotion(renderer, item.Position, originX, originY, tileSize);
                    break;
                case ItemKind.Key:
                    DrawKey(renderer, item.Position, originX, originY, tileSize);
                    break;
            }
        }
    }

    private unsafe void DrawGold(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize)
    {
        FillCell(renderer, point, originX, originY, tileSize, 5, 4, 6, 1, new Rgba(255, 238, 142, 255));
        FillCell(renderer, point, originX, originY, tileSize, 4, 5, 8, 6, new Rgba(231, 181, 60, 255));
        FillCell(renderer, point, originX, originY, tileSize, 5, 11, 6, 1, new Rgba(145, 96, 32, 255));
        FillCell(renderer, point, originX, originY, tileSize, 6, 6, 2, 1, new Rgba(255, 249, 177, 255));
    }

    private unsafe void DrawPotion(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize)
    {
        FillCell(renderer, point, originX, originY, tileSize, 7, 2, 2, 3, new Rgba(173, 184, 210, 255));
        FillCell(renderer, point, originX, originY, tileSize, 5, 5, 6, 2, new Rgba(216, 226, 244, 255));
        FillCell(renderer, point, originX, originY, tileSize, 4, 7, 8, 6, new Rgba(126, 81, 213, 255));
        FillCell(renderer, point, originX, originY, tileSize, 5, 8, 6, 4, new Rgba(185, 88, 224, 255));
        FillCell(renderer, point, originX, originY, tileSize, 6, 8, 1, 2, new Rgba(247, 203, 255, 255));
    }

    private unsafe void DrawKey(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize)
    {
        var gold = new Rgba(245, 220, 94, 255);
        FillCell(renderer, point, originX, originY, tileSize, 3, 5, 5, 5, gold);
        FillCell(renderer, point, originX, originY, tileSize, 5, 7, 1, 1, new Rgba(32, 29, 20, 255));
        FillCell(renderer, point, originX, originY, tileSize, 8, 7, 6, 2, gold);
        FillCell(renderer, point, originX, originY, tileSize, 12, 9, 1, 2, gold);
        FillCell(renderer, point, originX, originY, tileSize, 14, 9, 1, 2, gold);
        FillCell(renderer, point, originX, originY, tileSize, 4, 4, 3, 1, new Rgba(255, 250, 157, 255));
    }

    // AI-generated
    private unsafe void DrawHero(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize)
    {
        var outline = new Rgba(9, 10, 15, 255);
        var mask = new Rgba(244, 239, 255, 255);
        var maskShade = new Rgba(219, 207, 234, 255);
        var cloak = new Rgba(19, 24, 35, 255);
        var cloakEdge = new Rgba(70, 78, 112, 255);
        var nail = new Rgba(218, 218, 235, 255);

        FillCell(renderer, point, originX, originY, tileSize, 4, 8, 8, 3, cloakEdge);
        FillCell(renderer, point, originX, originY, tileSize, 3, 9, 10, 2, cloakEdge);
        FillCell(renderer, point, originX, originY, tileSize, 4, 10, 8, 2, new Rgba(43, 50, 78, 255));
        FillCell(renderer, point, originX, originY, tileSize, 6, 11, 5, 4, cloak);
        FillCell(renderer, point, originX, originY, tileSize, 6, 14, 2, 1, new Rgba(8, 10, 16, 255));
        FillCell(renderer, point, originX, originY, tileSize, 10, 13, 2, 1, new Rgba(8, 10, 16, 255));

        FillCell(renderer, point, originX, originY, tileSize, 2, 8, 2, 1, cloakEdge);
        FillCell(renderer, point, originX, originY, tileSize, 12, 8, 2, 1, cloakEdge);
        FillCell(renderer, point, originX, originY, tileSize, 1, 7, 2, 1, new Rgba(102, 111, 154, 255));
        FillCell(renderer, point, originX, originY, tileSize, 13, 7, 2, 1, new Rgba(102, 111, 154, 255));

        FillCell(renderer, point, originX, originY, tileSize, 4, 1, 1, 5, outline);
        FillCell(renderer, point, originX, originY, tileSize, 3, 0, 1, 3, outline);
        FillCell(renderer, point, originX, originY, tileSize, 2, 0, 1, 2, mask);
        FillCell(renderer, point, originX, originY, tileSize, 3, 1, 1, 3, mask);
        FillCell(renderer, point, originX, originY, tileSize, 4, 4, 1, 2, mask);

        FillCell(renderer, point, originX, originY, tileSize, 11, 1, 1, 5, outline);
        FillCell(renderer, point, originX, originY, tileSize, 12, 0, 1, 3, outline);
        FillCell(renderer, point, originX, originY, tileSize, 13, 0, 1, 2, mask);
        FillCell(renderer, point, originX, originY, tileSize, 12, 1, 1, 3, mask);
        FillCell(renderer, point, originX, originY, tileSize, 11, 4, 1, 2, mask);

        FillCell(renderer, point, originX, originY, tileSize, 4, 4, 8, 1, outline);
        FillCell(renderer, point, originX, originY, tileSize, 3, 5, 10, 4, outline);
        FillCell(renderer, point, originX, originY, tileSize, 4, 4, 8, 4, mask);
        FillCell(renderer, point, originX, originY, tileSize, 5, 8, 6, 1, mask);
        FillCell(renderer, point, originX, originY, tileSize, 10, 5, 1, 3, maskShade);
        FillCell(renderer, point, originX, originY, tileSize, 4, 7, 2, 1, maskShade);

        FillCell(renderer, point, originX, originY, tileSize, 5, 6, 2, 3, outline);
        FillCell(renderer, point, originX, originY, tileSize, 9, 6, 2, 3, outline);

        FillCell(renderer, point, originX, originY, tileSize, 12, 8, 4, 1, outline);
        FillCell(renderer, point, originX, originY, tileSize, 13, 7, 3, 1, nail);
        FillCell(renderer, point, originX, originY, tileSize, 15, 7, 1, 1, new Rgba(255, 255, 255, 255));
    }
    // end AI-generated

    private unsafe void DrawSlime(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize, LevelTheme theme)
    {
        var body = theme switch
        {
            LevelTheme.Thorn => new Rgba(102, 168, 71, 255),
            LevelTheme.Moonlit => new Rgba(94, 91, 191, 255),
            _ => new Rgba(172, 61, 75, 255)
        };
        var highlight = theme switch
        {
            LevelTheme.Thorn => new Rgba(153, 213, 92, 255),
            LevelTheme.Moonlit => new Rgba(140, 135, 236, 255),
            _ => new Rgba(219, 86, 96, 255)
        };
        var shade = theme switch
        {
            LevelTheme.Thorn => new Rgba(69, 116, 56, 255),
            LevelTheme.Moonlit => new Rgba(62, 57, 138, 255),
            _ => new Rgba(139, 45, 63, 255)
        };

        FillCell(renderer, point, originX, originY, tileSize, 4, 11, 8, 2, new Rgba(49, 24, 34, 180));
        FillCell(renderer, point, originX, originY, tileSize, 4, 6, 8, 6, body);
        FillCell(renderer, point, originX, originY, tileSize, 5, 4, 6, 3, highlight);
        FillCell(renderer, point, originX, originY, tileSize, 3, 8, 10, 3, shade);
        FillCell(renderer, point, originX, originY, tileSize, 6, 7, 1, 2, new Rgba(240, 237, 207, 255));
        FillCell(renderer, point, originX, originY, tileSize, 10, 7, 1, 2, new Rgba(240, 237, 207, 255));
        FillCell(renderer, point, originX, originY, tileSize, 6, 8, 1, 1, new Rgba(24, 19, 22, 255));
        FillCell(renderer, point, originX, originY, tileSize, 10, 8, 1, 1, new Rgba(24, 19, 22, 255));
    }

    private unsafe void DrawHealth(Renderer* renderer, int health, int x, int y, int tileSize)
    {
        var unit = Math.Max(2, tileSize / 5);
        for (var i = 0; i < Player.MaximumHealth; i++)
        {
            var color = i < health ? new Rgba(226, 75, 92, 255) : new Rgba(55, 60, 72, 255);
            var left = x + (i * (unit + 4));
            FillRect(renderer, left, y + 1, unit / 2, unit / 2, color);
            FillRect(renderer, left + (unit / 2), y + 1, unit / 2, unit / 2, color);
            FillRect(renderer, left, y + (unit / 3), unit, unit / 2, color);
            FillRect(renderer, left + (unit / 4), y + unit - 1, unit / 2, unit / 2, color);
        }
    }

    private unsafe void DrawLevelProgress(Renderer* renderer, GameSnapshot snapshot, int originX, int originY, int tileSize)
    {
        var pipSize = Math.Max(7, tileSize / 4);
        var spacing = pipSize + 5;
        var startX = originX + (snapshot.Map.Width * tileSize) - (snapshot.TotalLevels * spacing);
        var y = Math.Max(6, originY - Scale(8, tileSize));

        for (var i = 0; i < snapshot.TotalLevels; i++)
        {
            var color = i < snapshot.LevelNumber
                ? new Rgba(82, 210, 202, 255)
                : new Rgba(55, 61, 76, 255);
            FillRect(renderer, startX + (i * spacing), y, pipSize, pipSize, color);
            FillRect(renderer, startX + (i * spacing) + 2, y + 2, Math.Max(1, pipSize - 4), Math.Max(1, pipSize - 4), new Rgba(16, 20, 29, 255));

            if (i < snapshot.LevelNumber)
            {
                FillRect(renderer, startX + (i * spacing) + 3, y + 3, Math.Max(1, pipSize - 6), Math.Max(1, pipSize - 6), new Rgba(117, 247, 225, 255));
            }
        }
    }

    private unsafe void DrawStatusBorder(GameSnapshot snapshot, Renderer* renderer, int originX, int originY, int tileSize)
    {
        var color = snapshot.Status switch
        {
            GameStatus.LevelCleared => new Rgba(77, 220, 218, 255),
            GameStatus.Won => new Rgba(77, 220, 218, 255),
            GameStatus.Lost => new Rgba(220, 73, 83, 255),
            _ => new Rgba(102, 113, 138, 255)
        };
        var rect = new FRect
        {
            X = originX - 4,
            Y = originY - 4,
            W = (tileSize * snapshot.Map.Width) + 8,
            H = (tileSize * snapshot.Map.Height) + 8
        };

        _sdl.SetRenderDrawColor(renderer, color.R, color.G, color.B, color.A);
        _sdl.RenderDrawRectF(renderer, &rect);
    }

    // AI-generated
    private unsafe void DrawOverlay(Renderer* renderer, GameSnapshot snapshot, int width, int height)
    {
        if (snapshot.Status == GameStatus.Running)
        {
            return;
        }

        var panelWidth = Math.Min(width - 48, 360);
        var panelHeight = Math.Min(height - 48, 260);
        var x = (width - panelWidth) / 2;
        var y = (height - panelHeight) / 2;

        FillRect(renderer, x - 4, y - 4, panelWidth + 8, panelHeight + 8, new Rgba(6, 8, 13, 255));
        FillRect(renderer, x, y, panelWidth, panelHeight, new Rgba(17, 21, 32, 255));
        FillRect(renderer, x + 8, y + 8, panelWidth - 16, 3, new Rgba(86, 96, 130, 255));
        FillRect(renderer, x + 8, y + panelHeight - 11, panelWidth - 16, 3, new Rgba(86, 96, 130, 255));

        switch (snapshot.Status)
        {
            case GameStatus.LevelCleared:
                DrawGateEmblem(renderer, x + (panelWidth / 2), y + 42, panelWidth, snapshot.LevelNumber);
                break;
            case GameStatus.Won:
                DrawVictoryEmblem(renderer, x + (panelWidth / 2), y + 42, panelWidth);
                break;
            case GameStatus.Lost:
                DrawDeathEmblem(renderer, x + (panelWidth / 2), y + 42, panelWidth);
                break;
        }
    }

    private unsafe void DrawGateEmblem(Renderer* renderer, int centerX, int top, int panelWidth, int levelNumber)
    {
        FillRect(renderer, centerX - 42, top + 36, 84, 76, new Rgba(31, 78, 94, 255));
        FillRect(renderer, centerX - 34, top + 24, 68, 18, new Rgba(84, 214, 212, 255));
        FillRect(renderer, centerX - 28, top + 42, 56, 58, new Rgba(102, 241, 224, 255));
        FillRect(renderer, centerX - 10, top + 32, 20, 76, new Rgba(226, 255, 244, 255));
        FillRect(renderer, centerX - 58, top + 130, 116, 8, new Rgba(51, 63, 92, 255));

        for (var i = 0; i < levelNumber; i++)
        {
            FillRect(renderer, centerX - 34 + (i * 28), top + 150, 18, 18, new Rgba(117, 247, 225, 255));
        }

        FillRect(renderer, centerX - (panelWidth / 4), top + 184, panelWidth / 2, 6, new Rgba(71, 188, 182, 255));
    }

    private unsafe void DrawVictoryEmblem(Renderer* renderer, int centerX, int top, int panelWidth)
    {
        FillRect(renderer, centerX - 48, top + 22, 96, 76, new Rgba(245, 213, 91, 255));
        FillRect(renderer, centerX - 68, top + 34, 22, 34, new Rgba(179, 127, 43, 255));
        FillRect(renderer, centerX + 46, top + 34, 22, 34, new Rgba(179, 127, 43, 255));
        FillRect(renderer, centerX - 34, top + 98, 68, 14, new Rgba(201, 150, 49, 255));
        FillRect(renderer, centerX - 18, top + 112, 36, 26, new Rgba(245, 213, 91, 255));
        FillRect(renderer, centerX - 56, top + 138, 112, 14, new Rgba(201, 150, 49, 255));
        FillRect(renderer, centerX - 28, top + 36, 56, 10, new Rgba(255, 248, 168, 255));
        FillRect(renderer, centerX - (panelWidth / 4), top + 184, panelWidth / 2, 6, new Rgba(245, 213, 91, 255));
    }

    private unsafe void DrawDeathEmblem(Renderer* renderer, int centerX, int top, int panelWidth)
    {
        FillRect(renderer, centerX - 48, top + 26, 96, 78, new Rgba(221, 225, 235, 255));
        FillRect(renderer, centerX - 36, top + 14, 72, 24, new Rgba(245, 248, 255, 255));
        FillRect(renderer, centerX - 28, top + 58, 18, 24, new Rgba(8, 10, 16, 255));
        FillRect(renderer, centerX + 10, top + 58, 18, 24, new Rgba(8, 10, 16, 255));
        FillRect(renderer, centerX - 7, top + 86, 14, 10, new Rgba(8, 10, 16, 255));
        FillRect(renderer, centerX - 34, top + 104, 68, 12, new Rgba(221, 225, 235, 255));
        FillRect(renderer, centerX - 40, top + 130, 80, 10, new Rgba(92, 101, 124, 255));
        FillRect(renderer, centerX - 52, top + 142, 104, 10, new Rgba(92, 101, 124, 255));
        FillRect(renderer, centerX - (panelWidth / 4), top + 184, panelWidth / 2, 6, new Rgba(220, 73, 83, 255));
    }
    // end AI-generated

    private unsafe void FillTile(Renderer* renderer, GridPoint point, int originX, int originY, int tileSize, Rgba color, int inset)
    {
        FillRect(
            renderer,
            originX + (point.X * tileSize) + inset,
            originY + (point.Y * tileSize) + inset,
            tileSize - (inset * 2),
            tileSize - (inset * 2),
            color);
    }

    private unsafe void FillCell(
        Renderer* renderer,
        GridPoint point,
        int originX,
        int originY,
        int tileSize,
        int cellX,
        int cellY,
        int cellWidth,
        int cellHeight,
        Rgba color)
    {
        FillRect(
            renderer,
            originX + (point.X * tileSize) + Scale(cellX, tileSize),
            originY + (point.Y * tileSize) + Scale(cellY, tileSize),
            Math.Max(1, Scale(cellWidth, tileSize)),
            Math.Max(1, Scale(cellHeight, tileSize)),
            color);
    }

    private unsafe void FillRect(Renderer* renderer, int x, int y, int width, int height, Rgba color)
    {
        var rect = new FRect { X = x, Y = y, W = width, H = height };
        _sdl.SetRenderDrawColor(renderer, color.R, color.G, color.B, color.A);
        _sdl.RenderFillRectF(renderer, &rect);
    }

    private static int Scale(int value, int tileSize)
    {
        return Math.Max(1, (value * tileSize) / 16);
    }

    private readonly record struct Rgba(byte R, byte G, byte B, byte A);

    // AI-generated
    private sealed record ThemePalette(
        Rgba Background,
        Rgba Floor,
        Rgba FloorLight,
        Rgba FloorDark,
        Rgba Wall,
        Rgba WallLight,
        Rgba WallDark,
        Rgba Trap,
        Rgba TrapLight,
        Rgba Portal,
        Rgba PortalLight,
        Rgba PortalClosed,
        Rgba PortalDark)
    {
        public static ThemePalette For(LevelTheme theme)
        {
            return theme switch
            {
                LevelTheme.Thorn => new ThemePalette(
                    new Rgba(8, 15, 12, 255),
                    new Rgba(24, 38, 30, 255),
                    new Rgba(41, 66, 45, 255),
                    new Rgba(13, 24, 18, 255),
                    new Rgba(45, 68, 48, 255),
                    new Rgba(78, 107, 66, 255),
                    new Rgba(24, 40, 30, 255),
                    new Rgba(128, 164, 82, 255),
                    new Rgba(214, 229, 132, 255),
                    new Rgba(126, 220, 97, 255),
                    new Rgba(190, 255, 148, 255),
                    new Rgba(60, 102, 60, 255),
                    new Rgba(27, 54, 35, 255)),
                LevelTheme.Moonlit => new ThemePalette(
                    new Rgba(7, 9, 22, 255),
                    new Rgba(23, 27, 52, 255),
                    new Rgba(42, 50, 86, 255),
                    new Rgba(13, 16, 34, 255),
                    new Rgba(100, 38, 48, 255),
                    new Rgba(158, 64, 70, 255),
                    new Rgba(54, 22, 33, 255),
                    new Rgba(146, 154, 211, 255),
                    new Rgba(229, 234, 255, 255),
                    new Rgba(129, 139, 255, 255),
                    new Rgba(203, 209, 255, 255),
                    new Rgba(65, 72, 135, 255),
                    new Rgba(25, 31, 70, 255)),
                _ => new ThemePalette(
                    new Rgba(10, 12, 18, 255),
                    new Rgba(25, 29, 38, 255),
                    new Rgba(44, 50, 62, 255),
                    new Rgba(14, 17, 24, 255),
                    new Rgba(51, 57, 72, 255),
                    new Rgba(82, 91, 111, 255),
                    new Rgba(30, 34, 45, 255),
                    new Rgba(152, 162, 184, 255),
                    new Rgba(226, 232, 242, 255),
                    new Rgba(51, 205, 214, 255),
                    new Rgba(105, 239, 220, 255),
                    new Rgba(48, 94, 116, 255),
                    new Rgba(27, 54, 68, 255))
            };
        }
    }
    // end AI-generated
}
