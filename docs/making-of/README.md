# The Making of TheLight

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](../CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

*TheLight* starts from *Queen of the Darkness* 1.0.0.0. The story up to that point is in that game's own making-of (its chapters 001 to 035); where this repository's files mention a chapter number from before 001 here, they mean those chapters, not this one's.

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-setup/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-05 | [Setting up from Queen of the Darkness](001-setup.md) | Queen of the Darkness's engine and content come across under the name TheLight. |
| 002 | 2026-12-05 | [A deck for Lady Light](002-lady-light-deck.md) | Lady Light gets a 40-card White deck from the Unlimited set (and, in 003, becomes the player). |
| 003 | 2026-12-05 | [Lady Light is the player](003-lady-light-is-the-player.md) | Match.json now names Lady Light, with her White deck, as the player instead of Dronningen. |
| 004 | 2026-12-05 | [Mana becomes Shards](004-mana-becomes-shards.md) | Mana is Shards; a Shard phase lets each side put a card into its Shardwell; the well refills at turn start. |
| 005 | 2026-12-05 | [A circle for each colour](005-shard-color-circles.md) | Six 20px colour circles in an arc along the right of the player's portrait; what they show is open. |
| 006 | 2026-12-05 | [Colour circles follow the bands](006-color-circles-follow-the-bands.md) | The circles are 15px and spread evenly between the right edges of the shards and life bands. |
| 007 | 2026-12-05 | [Colour circles between the deck and shards counters](007-color-circles-between-deck-and-shards.md) | The circles move to the left of the portrait, sized to fit between the Deck and Shard counters with a 3px buffer. |
| 008 | 2026-12-05 | [Whole code base review](008-whole-code-base-review.md) | Fixed a lost-draw bug, split the 2,400-line board scene into ten files, removed repetition, completed XML docs, added tests. |
| 009 | 2026-12-05 | [Babble voices](009-babble-voices.md) | Characters speak in procedural babble: one blip per letter, shaped by a voice profile in AppData; click a portrait to hear it. |
| 010 | 2026-12-05 | [Robotic formant speech](010-formant-speech.md) | A second voice engine: text becomes speech sounds by spelling rules and is spoken by a formant synthesizer, so the words can be understood; each voice picks babble or formant. |
| 011 | 2026-12-05 | [A more human formant voice](011-human-formant-voice.md) | Glottal pulse with jitter and breath, stress, phrase melody, rhythm, coarticulation and a pronunciation dictionary in AppData make the formant voice sound more like a person. |
| 012 | 2026-12-05 | [Five buttons on the title screen](012-title-screen-buttons.md) | Play, Deckbuilder, Collection, Settings and Quit buttons, defined in TitleScreen.json. |
| 013 | 2026-12-05 | [The Close button asks to forfeit on the board](013-close-button-asks-to-forfeit.md) | The window's Close button asks the screen's own question: forfeit on the board, exit on the title screen. |
| 014 | 2026-12-05 | [The starting town](014-starting-town.md) | Play opens the town artwork, which scales to fit the window. |
| 015 | 2026-12-05 | [Town states and debug mode](015-town-debug-mode.md) | A startup marker enables chimney clicks to cycle through five town states. |
| 016 | 2026-12-05 | [Town lighting](016-town-lighting.md) | Each town state changes the lighting, and Night loops back to Daytime. |
| 017 | 2026-12-05 | [Weather effects](017-weather-effects.md) | The upper-right chimney cycles animated sunlight, wind and rain in debug mode. |
| 018 | 2026-12-05 | [Debug marker diagnostics](018-debug-marker-diagnostics.md) | Startup diagnostics report the exact runtime marker path and whether debug mode is enabled. |
| 019 | 2026-12-05 | [Weather animation and audio](019-weather-animation-and-audio.md) | Sunshafts drift and fade, treetops sway, leaves cross the square, and wind and rain have sound. |
| 020 | 2026-12-05 | [Thunderstorms](020-thunderstorms.md) | Slower, more varied sunshafts, more wind-driven foliage, and thunderstorms. |
| 021 | 2026-12-05 | [Town signs](021-town-signs.md) | Hanging signs identify Donny's Tavern, Treehorn Inn, and Quintana Temple. |
