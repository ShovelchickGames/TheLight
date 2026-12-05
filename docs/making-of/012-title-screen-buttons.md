<!-- 261205_code -->
<!-- 261205_documentation -->

# 012: Five buttons on the title screen

- **Date:** 2026-12-05
- **Status:** Done
- **Area:** gameplay, content

## The goal

The title screen had Play and Collection. It now shows five buttons: Play, Deckbuilder, Collection, Settings and Quit. Play starts the game; the three new ones are placeholders with no action yet.

## What we did

- `Game/TitleScreen/TitleScreen.json` lost `collectionButton` and gained `menuButtons`: the font, size, gap and colours, and a `buttons` list of `text` and optional `action` (`Collection`, or none for a placeholder).
- `TitleScene` draws the list in a row with Play, lays Play and the buttons out as one centred row (shrunk to `maxRowWidthFraction` of the window if too wide), and acts only on `Collection`. The record types are in `src/Data/Settings.cs` (`MenuButtonsSettings`, `MenuButton`, `TitleAction`).
- Added `TitleMenuTests` and updated `CollectionDataTests`.

## Decisions and trade-offs

- **Decision:** The names and order (Play, Deckbuilder, Collection, Settings, Quit) are the owner's. Collection already worked, so it keeps working; Deckbuilder, Settings and Quit are placeholders.
- **Decision:** Quit is a placeholder for now; Esc and the window's Close button still ask to exit.
- The buttons are text on the same black fill as Collection, a little shorter so five fit; the Play image shrinks a little to make room.

## Verification

`dotnet build` succeeded with no warnings and `dotnet test` passed all 184 tests. I did not run the game, so the look of the row of buttons (sizes and spacing in a 1000×700 window) has not been seen.

## What's next

Give Deckbuilder, Settings and Quit their actions by adding values to `TitleAction`.
