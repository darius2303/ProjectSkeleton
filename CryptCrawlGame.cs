namespace TheAdventure;

public sealed class CryptCrawlGame
{
    private readonly int _startingHighScore;
    private DungeonMap _map = DungeonMap.Create(DungeonMap.Levels[0]);
    private List<Item> _items = [];
    private List<Slime> _monsters = [];
    private Player _player = new(new GridPoint(1, 1));
    private Inventory _inventory = new(0, false);
    private GameStatus _status = GameStatus.Running;
    private int _completedLevels;
    private int _levelIndex;
    private int _turns;

    public CryptCrawlGame(int highScore)
    {
        _startingHighScore = highScore;
        HighScore = highScore;
        Restart();
    }

    public int Score
    {
        get
        {
            var clearBonus = _completedLevels * 60;
            var finalBonus = _status == GameStatus.Won ? 120 : 0;
            var healthBonus = _player.Health * 5;
            return (_inventory.Gold * 10) + (Inventory.HasKey ? 20 : 0) + clearBonus + finalBonus + healthBonus - _turns;
        }
    }

    public int HighScore { get; private set; }

    public Inventory Inventory => _inventory;

    public GameSnapshot Snapshot => new(
        _map,
        _player,
        _monsters,
        _items,
        _inventory,
        _status,
        _levelIndex + 1,
        DungeonMap.Levels.Count,
        _map.Level.Name,
        Score,
        HighScore);

    public void Update(PlayerInput input)
    {
        if (input.Command == PlayerCommand.Restart)
        {
            Restart();
            return;
        }

        if (input.Command == PlayerCommand.Continue && _status == GameStatus.LevelCleared)
        {
            LoadLevel(_levelIndex + 1, keepProgress: true);
            return;
        }

        if (_status != GameStatus.Running || input.Command != PlayerCommand.Move)
        {
            return;
        }

        var moved = TryMovePlayer(input.Direction);
        if (!moved)
        {
            return;
        }

        _turns++;
        if (_status != GameStatus.Running)
        {
            HighScore = Math.Max(HighScore, Score);
            return;
        }

        MoveMonsters();

        if (!_player.IsAlive)
        {
            _status = GameStatus.Lost;
        }

        HighScore = Math.Max(HighScore, Score);
    }

    private void Restart()
    {
        _completedLevels = 0;
        _levelIndex = 0;
        _turns = 0;
        _inventory = new Inventory(0, false);
        LoadLevel(_levelIndex, keepProgress: false);
        HighScore = _startingHighScore;
    }

    private void LoadLevel(int levelIndex, bool keepProgress)
    {
        _levelIndex = levelIndex;
        _map = DungeonMap.Create(DungeonMap.Levels[_levelIndex]);
        _inventory = keepProgress ? _inventory with { HasKey = false } : new Inventory(0, false);
        _status = GameStatus.Running;

        var objects = _map.ReadObjects().ToList();
        var playerStart = objects.Single(obj => obj.Symbol == 'P').Position;

        _player = keepProgress ? new Player(playerStart, _player.Health) : new Player(playerStart);
        _monsters = objects
            .Where(obj => obj.Symbol == 'M')
            .Select(obj => new Slime(obj.Position))
            .ToList();
        _items = objects
            .Where(obj => obj.Symbol is 'G' or 'H' or 'K')
            .Select(obj => new Item(
                obj.Symbol switch
                {
                    'G' => ItemKind.Gold,
                    'H' => ItemKind.Potion,
                    'K' => ItemKind.Key,
                    _ => throw new InvalidDungeonSymbolException(obj.Symbol)
                },
                obj.Position))
            .ToList();
    }

    private bool TryMovePlayer(Direction direction)
    {
        var destination = _player.Position + direction;
        if (!_map.IsWalkable(destination))
        {
            return false;
        }

        var monster = _monsters.FirstOrDefault(enemy => enemy.Position == destination);
        if (monster is not null)
        {
            monster.Damage(1);
            _monsters = _monsters.Where(enemy => enemy.IsAlive).ToList();
            return true;
        }

        _player.MoveTo(destination);
        CollectItemAt(destination);

        if (_map[destination] == TileKind.Exit && _inventory.HasKey)
        {
            _completedLevels = Math.Max(_completedLevels, _levelIndex + 1);
            _status = _levelIndex == DungeonMap.Levels.Count - 1 ? GameStatus.Won : GameStatus.LevelCleared;
            HighScore = Math.Max(HighScore, Score);
            return true;
        }

        if (_map[destination] == TileKind.Trap)
        {
            _player.Damage(1);
        }

        return true;
    }

    private void CollectItemAt(GridPoint position)
    {
        var item = _items.FirstOrDefault(candidate => candidate.Position == position);
        if (item is null)
        {
            return;
        }

        if (item.Kind == ItemKind.Potion)
        {
            _player.Heal(2);
        }
        else
        {
            _inventory = _inventory.Add(item.Kind);
        }

        _items.Remove(item);
    }

    private void MoveMonsters()
    {
        foreach (var monster in _monsters)
        {
            var direction = ChooseMonsterDirection(monster);
            var destination = monster.Position + direction;

            if (!_map.IsWalkable(destination) || _monsters.Any(other => other != monster && other.Position == destination))
            {
                continue;
            }

            if (destination == _player.Position)
            {
                _player.Damage(1);
                continue;
            }

            monster.StepTo(destination);
        }
    }

    // AI-generated
    private Direction ChooseMonsterDirection(Slime monster)
    {
        var directions = new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right };
        var validDirections = directions
            .Where(direction => _map.IsWalkable(monster.Position + direction))
            .Where(direction => !_monsters.Any(other => other != monster && other.Position == monster.Position + direction))
            .ToList();

        if (validDirections.Count == 0)
        {
            return Direction.None;
        }

        var nonBacktrackingDirections = validDirections
            .Where(direction => monster.Position + direction != monster.PreviousPosition)
            .ToList();
        var usefulDirections = nonBacktrackingDirections.Count > 0 ? nonBacktrackingDirections : validDirections;
        var distanceToPlayer = monster.Position.ManhattanDistanceTo(_player.Position);

        if (distanceToPlayer <= 6)
        {
            return usefulDirections
                .OrderBy(direction => (monster.Position + direction).ManhattanDistanceTo(_player.Position))
                .ThenBy(direction => DirectionTieBreaker(monster, direction))
                .First();
        }

        return usefulDirections
            .OrderBy(direction => DirectionTieBreaker(monster, direction))
            .First();
    }

    private int DirectionTieBreaker(Slime monster, Direction direction)
    {
        var destination = monster.Position + direction;
        return Math.Abs((destination.X * 17) + (destination.Y * 31) + (_turns * 7)) % 97;
    }
    // end AI-generated
}
