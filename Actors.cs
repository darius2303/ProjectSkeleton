namespace TheAdventure;

public interface IActor
{
    GridPoint Position { get; }
}
public abstract class Actor : IActor
{
    protected Actor(GridPoint position, int health)
    {
        Position = position;
        Health = health;
    }

    public GridPoint Position { get; protected set; }

    public int Health { get; protected set; }

    public bool IsAlive => Health > 0;

    public void MoveTo(GridPoint position)
    {
        Position = position;
    }

    public void Damage(int amount)
    {
        Health = Math.Max(0, Health - amount);
    }
}

public sealed class Player : Actor
{
    public const int MaximumHealth = 6;

    public Player(GridPoint position)
        : base(position, MaximumHealth)
    {
    }

    public Player(GridPoint position, int health)
        : base(position, Math.Clamp(health, 1, MaximumHealth))
    {
    }

    public void Heal(int amount)
    {
        Health = Math.Min(MaximumHealth, Health + amount);
    }
}

public sealed class Slime : Actor
{
    public Slime(GridPoint position)
        : base(position, 1)
    {
        PreviousPosition = position;
    }

    public GridPoint PreviousPosition { get; private set; }

    public void StepTo(GridPoint position)
    {
        PreviousPosition = Position;
        MoveTo(position);
    }
}
