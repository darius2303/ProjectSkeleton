# Crypt Crawl

Crypt Crawl is a tiny turn-based rogue-like built on the ProjectSkeleton SDL starter. Fight through three dungeon levels, collect gold, find each key, avoid spike traps, drink potions when you need health, and reach the final exit before the slimes wear you down.

Each level has a different visual theme: cold crypt stone, green thorn halls, and a blue moonlit vault. Slimes only hurt the player when they try to move into the player's tile, so standing next to one is dangerous but does not deal automatic damage.

## Build and Run

```powershell
dotnet run
```

Controls:

- `WASD` or arrow keys: move
- `Space` or `Enter`: continue after clearing a level
- `R`: restart
- `Esc`: quit

The current level, score, and best score are shown in the window title. The best score is saved to `crypt-crawl-save.json` in the build output folder and is loaded again on the next run.

## Requirements Checklist

- Game loop: `GameLoop` handles input, update, render.
- User input: keyboard controls are mapped in `PlayerInput`.
- Win/loss: clear all three levels by reaching each exit with the key, lose when health reaches zero.
- State: the game tracks dungeon levels, traps, player health, inventory, items, monsters, score, and status.
- Persistence: high score is saved and loaded with JSON.

## C# Features Used

- Interfaces: `IActor`, `IAsyncStore<T>`
- Inheritance: `Actor`, `Player`, `Slime`
- Generics: `JsonFileStore<T>`
- Async/await: high score load/save
- LINQ: map object setup, enemy movement, collision checks
- Pattern matching: input handling and tile/item rendering
- Custom exception: `InvalidDungeonSymbolException`
