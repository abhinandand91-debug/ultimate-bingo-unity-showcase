# PlaySwip version (branch `playswip_bingo`)

One game after another, with nothing to choose.

- Menu: PLAY starts a game straight away. There are no levels, no loadout screen, no tutorial and no shop (their buttons are hidden).
- Power-ups: a fixed set (`GameConfig.loadout`, five by default), fully stocked at the start of every game with `starterCharges` of each. Nothing is saved or bought: `ContinuousInventory` refills them before each game.
- When a game ends the result screen offers PLAY AGAIN only; the next game starts with the full set again.
- The high score is still kept.

It is one switch: `GameConfig.continuousPlay` (turned on by `BingoProjectBuilder`). With it off, everything behaves like the classic game on `main`, and the classic code (levels, loadout, shop, tutorial, analytics) is still in the project.
