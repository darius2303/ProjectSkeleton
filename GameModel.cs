namespace TheAdventure;

public enum TileKind
{
    Floor,
    Wall,
    Trap,
    Exit
}

public enum ItemKind
{
    Gold,
    Potion,
    Key
}

public enum GameStatus
{
    Running,
    LevelCleared,
    Won,
    Lost
}

public enum LevelTheme
{
    Crypt,
    Thorn,
    Moonlit
}

public enum PlayerCommand
{
    None,
    Move,
    Continue,
    Restart,
    Quit
}

public readonly record struct GridPoint(int X, int Y)
{
    public static GridPoint operator +(GridPoint point, Direction direction)
    {
        return new GridPoint(point.X + direction.DeltaX, point.Y + direction.DeltaY);
    }

    public int ManhattanDistanceTo(GridPoint other)
    {
        return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
    }
}

public readonly record struct Direction(int DeltaX, int DeltaY)
{
    public static Direction Up { get; } = new(0, -1);
    public static Direction Down { get; } = new(0, 1);
    public static Direction Left { get; } = new(-1, 0);
    public static Direction Right { get; } = new(1, 0);
    public static Direction None { get; } = new(0, 0);
}

public readonly record struct PlayerInput(PlayerCommand Command, Direction Direction)
{
    public static PlayerInput None { get; } = new(PlayerCommand.None, Direction.None);

    public static PlayerInput FromKey(KeyCode key)
    {
        return key switch
        {
            KeyCode.W or KeyCode.Up => new PlayerInput(PlayerCommand.Move, Direction.Up),
            KeyCode.S or KeyCode.Down => new PlayerInput(PlayerCommand.Move, Direction.Down),
            KeyCode.A or KeyCode.Left => new PlayerInput(PlayerCommand.Move, Direction.Left),
            KeyCode.D or KeyCode.Right => new PlayerInput(PlayerCommand.Move, Direction.Right),
            KeyCode.Space or KeyCode.Return => new PlayerInput(PlayerCommand.Continue, Direction.None),
            KeyCode.R => new PlayerInput(PlayerCommand.Restart, Direction.None),
            KeyCode.Escape => new PlayerInput(PlayerCommand.Quit, Direction.None),
            _ => None
        };
    }
}

public readonly record struct Inventory(int Gold, bool HasKey)
{
    public Inventory Add(ItemKind item)
    {
        return item switch
        {
            ItemKind.Gold => this with { Gold = Gold + 1 },
            ItemKind.Key => this with { HasKey = true },
            ItemKind.Potion => this,
            _ => this
        };
    }
}

public sealed record Item(ItemKind Kind, GridPoint Position);

public sealed record DungeonLevel(string Name, LevelTheme Theme, string[] Layout);

public sealed record GameSnapshot(
    DungeonMap Map,
    Player Player,
    IReadOnlyList<Slime> Monsters,
    IReadOnlyList<Item> Items,
    Inventory Inventory,
    GameStatus Status,
    int LevelNumber,
    int TotalLevels,
    string LevelName,
    int Score,
    int HighScore);

public sealed record HighScoreData(int BestScore);
