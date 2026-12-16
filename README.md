# DarkKnightInvasion

A Mount & Blade II: Bannerlord singleplayer mod. A new faction, the Dark Knights led by Celene,
invades Calradia from the sea, takes a foothold in Vlandia and then stays as an ordinary kingdom.

## Requirements

- Bannerlord v1.5.7, War Sails (NavalDLC) recommended
- Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5 (MCM)

Without War Sails the invasion still works, but the army appears on land next to its target.

## How the invasion plays out

1. **Trigger.** In *Mod Options > Dark Knights Invasion* choose the trigger mode.
   - *Automatic*: starts once **both** the campaign day (default 100) and the player's clan tier (default 4) are reached.
   - *Assassination quest*: reserved for the quest (not in the mod yet). The quest starts the invasion with
     `InvasionStarter.Start(InvasionStarter.TriggerSource.Quest)`.
   - For testing, *8. Testing > Start the invasion now* starts it at once in a running campaign.
2. **Arrival.** Celene and 6 lords, 1000 men each, appear at sea off Galend with 8 Dromons per party, land and
   besiege Galend. Until they own their first town or castle the army is kept on that target, never loses cohesion
   and gets faster siege construction.
3. **Reinforcements.** 50 days after the invasion one wave of 5 parties × 300 men lands by sea, next to one of their
   own ports if they have one.
4. **After the first fief** the bonuses stop and the Dark Knights behave like any vanilla kingdom: peace, war,
   joining them or fighting them are all possible. The invasion does not end on its own.
5. **Defeat.** If they hold no fief and have no war party left, the kingdom and clan are removed.

Every number above can be changed in the MCM menu.

## Building

The project expects the repository inside the game's `Modules` folder and references the game DLLs from there.
Anywhere else it falls back to the `Bannerlord.ReferenceAssemblies` NuGet packages, so `dotnet build src`
also works without the game installed.

The culture and troop tree are still placeholders (imperial troops).
