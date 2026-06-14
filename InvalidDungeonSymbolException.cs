namespace TheAdventure;

public sealed class InvalidDungeonSymbolException : Exception
{
    public InvalidDungeonSymbolException(char symbol)
        : base($"Unexpected dungeon symbol '{symbol}'.")
    {
    }
}
