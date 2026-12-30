# Orchid Cavalry

Orchid Cavalry is a .NET MAUI game (CommunityToolkit.Mvvm) in which the player leads the Orchid Cavalry, managing characters, cities, factions, and quests turn by turn.

This document describes only what exists in the code. It does not invent or describe planned game content.

## What exists in the code

**Game state** (`OrchidCavalry.Domain.Game`)
- Characters, cities, factions, quests, lost artifacts, the current commander, completed/successfully-completed quest IDs, the number of turns taken, and alerts displayed between turns.
- Helpers to add/remove characters, cities, factions, and quests; to look up cities and factions by name; to adjust faction reputation; and to replace the leader with the highest-ranked, highest-skilled remaining member.
- A derived `GetScore()` (plus per-component accessors) sums successfully-completed quests, faction reputation earned since the start of the game (current total less the fixed factions' starting reputation), and turns survived.

**Characters** (`Character`)
- First/last name, titles (including "Orchid Cavalry Commander"), skills with values plus enhanced/debilitated state, victories/defeats, collected artifacts, and a rank derived from victories (Recruit through General).
- Skills can be enhanced, debilitated, or have their values adjusted (total skill value is capped at 35).

**Artifacts** (`Artifact`)
- A named item a character can collect. Artifacts have no other effect yet.
- When a character carrying artifacts suffers a fatal result in a quest, they lose a random artifact instead of dying. A coin flip decides whether they withdraw from the quest or fight on. The lost artifact goes into `Game.LostArtifacts`, out in the world.
- Artifacts come from specific quests (a quest's `Artifacts` list is awarded to the winning character, with award text each such quest supplies by overriding `GetArtifactAwardText`) or from fixed characters who join carrying them.
- Fixed artifacts (`FixedArtifacts`): The Book of Duress, which Angel Bane carries when they join. It has only the standard artifact behavior.

**Cities** (`City`)
- Name, biome, population, and the ID of the ruling faction.

**Factions** (`Faction`)
- A new game starts with Psycharium Outpost plus 7 random cities (`CityService.SeedStartingCitiesAsync`), founded like cities during play except that the factions the game starts with never rule them.
- Fixed factions (`FixedFactions`) exist at the start of every new game: the Order of Fire, with 4 reputation and no cities, The Necromantic League, with 12 reputation and no cities, and The Catharsis Outcasts, with 4 reputation and no cities. Father Samson joins once per game when the Order of Fire's reputation reaches 26; Abdulahi Sable joins once per game when The Necromantic League's reputation reaches 28. Once per quest, Abdulahi rolls Aura to revive a companion (not himself) who dies on a quest he is on: Minor Success or better revives them as they were and they fight on; a Catastrophe uses up the revive; a Fail does not. His revive roll has the same consequences for him as a quest roll. Angel Bane joins once per game when The Catharsis Outcasts' reputation reaches 26. Once per quest, on monster quests only, Angel rolls Knowledge to prevent the death of a character on the quest, themself included: Minor Success or better saves them and they withdraw from the quest; a Catastrophe uses up the save; a Fail does not. Angel's save roll has the same consequences for them as a quest roll, and comes before an artifact is lost or Abdulahi revives.
- Name and an Orchid Cavalry reputation value.

**Quests** (`Quest` abstract base; `MarauderQuest`, `MonsterQuest`, and unique quests)
- Title, description, city, mandatory/optional character slots, a time to start (prep turns) and a time to resolution, an artifact reward list, and skill-based resolutions.
- Resolving a quest rolls dice against character skills. Results can add titles, award a victory, modify city faction reputation, injure or kill characters, debilitate/enhance skills, or trigger a quest fail state.
- Unresolved quests expire one turn at a time.

**Dice** (`IDiceRoller` / `DiceRoller`)
- d20-based roll with enhanced/debilitated advantage/disadvantage, mapping results to Catastrophe, Fail, MinorSuccess, Success, or PerfectSuccess.

**Turn flow** (`GameplayService.NextTurnAsync`)
- Advances the turn counter, evaluates every active quest, generates new quests for undeployed characters, conscripts new members when the cavalry falls below 8 (a new game's Commander starts with 12 skill points spread randomly; conscripts have 1 to 6), and replaces the commander if the current one is gone. Each turn ends by saving the game.

**Saving** (`GameSaver`, `IGameSaver`)
- Serializes the game to `orchid.sav` in the app data directory using Newtonsoft.Json (`TypeNameHandling.Auto`), keeping a `.backup` of the previous save.

**UI** (.NET MAUI)
- A dark-fantasy skin defined in `Resources/Styles/Theme.xaml` (merged after `Colors.xaml`/`Styles.xaml`): night panel colours, gold accents, GreatVibes for page titles, OpenSans for body text. `Colors.xaml` holds the palette (`Night`, `Gold`, `Parchment`, ...); `Theme.xaml` holds the implicit `Label`/`Button`/`Border`/`Entry`/`Picker`/`ListView` styles plus keyed styles (`PageTitle`, `SectionTitle`, `StatValue`, `NavButton`, `PrimaryButton`, `GhostButton`).
- The Shell navigation bar is hidden (`Shell.NavBarIsVisible="False"`), so each pushed page carries its own `‹ Back` button; the WinUI title bar is forced to the dark theme in `Platforms/Windows/App.xaml.cs`.
- `MainPage`: title and start/exit.
- `Dashboard`: fixed sidebar (quests, cities, factions, commander, and the end-turn/alert button) plus a main panel with the commander card and score tiles (score, quests won, earned reputation, turns).
- `CharacterView`, `QuestView`, `CitiesView`, `FactionView`, `ChoiceView`: full pages (ChoiceView is modal) with headings, card layouts, and back navigation.
- Popup and view-model layer (`ViewModels/*`, `Services/*PopupService.cs`), wired up in `Registrations.cs` and `MauiProgram.cs`.

## Solution structure

| Project | Purpose | Target framework |
|---|---|---|
| `OrchidCavalry.Domain` | Domain models (game, character, city, faction, quest) and domain services (dice roller, unique-quest retrieval) | net10.0 |
| `OrchidCavalry.Services` | Application services (gameplay, character generation, city service, quest generation) | net10.0 |
| `OrchidCavalry` | MAUI app: views, view models, popups, service registration | net10.0-android, net10.0-ios, net10.0-maccatalyst, net10.0-windows10.0.19041.0 |
| `OrchidCavalry.Services.Tests` | xUnit tests covering Domain and Services | net10.0 |

Dependency direction: App → Services → Domain.

Domain model types are declared under the `OrchidCavalry.Domain` namespace and its `OrchidCavalry.Domain.*` sub-namespaces.

## How to build and run

Prerequisites: .NET SDK with the MAUI workloads installed.

Build the class libraries:
```
dotnet build OrchidCavalry.Domain\OrchidCavalry.Domain.csproj
dotnet build OrchidCavalry.Services\OrchidCavalry.Services.csproj
```

Build the whole solution:
```
dotnet build OrchidCavalry.sln
```

Run the tests:
```
dotnet test OrchidCavalry.sln
```

Run the app on Windows:
```
dotnet run --project OrchidCavalry\OrchidCavalry.csproj -f net10.0-windows10.0.19041.0 -p:WindowsAppSDKSelfContained=true
```

The agent commands `/play` and `/run` (`.opencode/commands/play.md`, `.opencode/commands/run.md`) both build the Windows target with the Windows App SDK bundled and launch the built executable detached, then check that the process stayed up:
```
dotnet build OrchidCavalry\OrchidCavalry.csproj -f net10.0-windows10.0.19041.0 -p:WindowsAppSDKSelfContained=true
Start-Process "OrchidCavalry\bin\Debug\net10.0-windows10.0.19041.0\win-x64\OrchidCavalry.exe"
```
`WindowsAppSDKSelfContained=true` is required for this: a framework-dependent build exits on startup with `COMException 0x80040154 (REGDB_E_CLASSNOTREG)` while auto-initializing the Windows App SDK.

Unpackaged Windows runs resolve the custom fonts from the output directory, and `MauiFont` items are only copied there by `dotnet publish`, so the project has a `CopyMauiFontsToOutputDirectory` target that copies them after every Windows build.

## Known state (from the code)

- There is no game-over condition by design: the game is an endless sandbox, and turns continue even if all characters die or all cities fall.
- No quest awards artifacts yet; the only artifact in play is The Book of Duress, carried by Angel Bane.
- 9 of the 15 defined skills are unused in quest resolution.
- Progress is expressed as a score (successfully-completed quests, faction reputation earned, and turns survived) rather than a win/loss state.
