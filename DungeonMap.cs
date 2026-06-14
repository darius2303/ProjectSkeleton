namespace TheAdventure;

public sealed class DungeonMap
{
    private readonly TileKind[,] _tiles;

    private DungeonMap(DungeonLevel level, TileKind[,] tiles)
    {
        Level = level;
        _tiles = tiles;
        Width = tiles.GetLength(0);
        Height = tiles.GetLength(1);
    }

    public DungeonLevel Level { get; }

    public int Width { get; }

    public int Height { get; }

    public TileKind this[GridPoint point] => _tiles[point.X, point.Y];

    // AI-generated
    public static IReadOnlyList<DungeonLevel> Levels { get; } =
    [
        new DungeonLevel(
            "Forgotten Gate",
            LevelTheme.Crypt,
            [
                "################",
                "#P..#......G...#",
                "#.#.#.####.###.#",
                "#.#...#..#...#.#",
                "#.###.#K.###.#.#",
                "#...#.#......#.#",
                "###.#.######.#.#",
                "#...#....G...#.#",
                "#.#####.######.#",
                "#.....#....#...#",
                "#.###.####.#.#.#",
                "#...#..G...#.#E#",
                "#.#.########.#.#",
                "#M#....M.....#.#",
                "#...G....H.....#",
                "################"
            ]),
        new DungeonLevel(
            "Thorn Halls",
            LevelTheme.Thorn,
            [
                "################",
                "#P....#....G...#",
                "####.##.######.#",
                "#....#....#....#",
                "#.##.#.##.#.##.#",
                "#G.#...#K...#..#",
                "##.#####.####.##",
                "#..M...#....#..#",
                "#.####.#.##.#.##",
                "#....#.#.##....#",
                "#.##.#.#.#######",
                "#..#...#....M..#",
                "##.#####.####..#",
                "#..^....G...#E.#",
                "#H....M.....#..#",
                "################"
            ]),
        new DungeonLevel(
            "Moonlit Vault",
            LevelTheme.Moonlit,
            [
                "################",
                "#P....#....G...#",
                "####..#.######.#",
                "#.....#......#.#",
                "#.##########.#.#",
                "#.#....K...#.#.#",
                "#.#.######.#.#.#",
                "#.#....G.#.#.#.#",
                "#.####.#.#.#.#.#",
                "#....#.#.#.#...#",
                "####.#.#.#.###.#",
                "#M...#.#.#...#E#",
                "#.####.#.###.#.#",
                "#...^..#.....#.#",
                "#H..M..G..M....#",
                "################"
            ])
    ];
    // end AI-generated

    public static DungeonMap Create(DungeonLevel level)
    {
        var layout = level.Layout;
        var width = layout[0].Length;
        var tiles = new TileKind[width, layout.Length];

        for (var y = 0; y < layout.Length; y++)
        {
            if (layout[y].Length != width)
            {
                throw new InvalidOperationException($"Level '{level.Name}' has inconsistent row widths.");
            }

            for (var x = 0; x < layout[y].Length; x++)
            {
                tiles[x, y] = layout[y][x] switch
                {
                    '#' => TileKind.Wall,
                    '^' => TileKind.Trap,
                    'E' => TileKind.Exit,
                    _ => TileKind.Floor
                };
            }
        }

        return new DungeonMap(level, tiles);
    }

    public bool Contains(GridPoint point)
    {
        return point.X >= 0 && point.Y >= 0 && point.X < Width && point.Y < Height;
    }

    public bool IsWalkable(GridPoint point)
    {
        return Contains(point) && this[point] != TileKind.Wall;
    }

    public IEnumerable<(char Symbol, GridPoint Position)> ReadObjects()
    {
        for (var y = 0; y < Level.Layout.Length; y++)
        {
            for (var x = 0; x < Level.Layout[y].Length; x++)
            {
                var symbol = Level.Layout[y][x];
                if (symbol is 'P' or 'M' or 'G' or 'H' or 'K')
                {
                    yield return (symbol, new GridPoint(x, y));
                }
            }
        }
    }
}
