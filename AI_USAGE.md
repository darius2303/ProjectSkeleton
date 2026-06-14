# AI Usage

Tools used:

- OpenAI Codex / GPT-5: chat-based planning, agentic coding assistance, gameplay iteration, renderer suggestions, README/PR description drafting, and debugging support.

How AI was used:

- Helped design the overall structure of the small rogue-like: game loop, map state, actors, inventory, scoring, and high-score persistence.
- Suggested and iterated on gameplay behavior, including level progression, enemy movement rules, traps, and win/lose screens.
- Helped create procedural pixel-art rendering code for the player, enemies, items, level themes, and overlay screens.
- Helped draft documentation and the pull request description.

Fully AI-generated regions:

- `DungeonMap.cs`: the marked `DungeonMap.Levels` block containing the three level layouts.
- `CryptCrawlGame.cs`: the marked enemy movement helper block, including `ChooseMonsterDirection` and `DirectionTieBreaker`.
- `SdlGameRenderer.cs`: the marked `DrawHero` block for the horned knight sprite.
- `SdlGameRenderer.cs`: the marked overlay/emblem block for level-clear, victory, and death screens.
- `SdlGameRenderer.cs`: the marked `ThemePalette` block for per-level visual palettes.

All fully AI-generated regions are marked with `// AI-generated` and `// end AI-generated` comments in the source.
