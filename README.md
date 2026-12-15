# Ultimate Bingo (Unity showcase)

A timed 75-ball bingo game in Unity 6 (6000.3.10f1): balls are called, you mark matching numbers on a 5x5 card, and
each level has a goal (lines, corners, X, blackout or a score). Boosters, a shop and Google Play Billing.

## About this public copy

This is the game's own code, data, UI art (generated in Figma Make) and sounds. Content from licensed third-party
packs is **not included**: the Brilliant Bingo kit, Cartoon FX Remaster, Epic Toon FX, a confetti pack and an unused
HyperCasual UI pack. Without them the menu music, the ball-arrival and win/lose jingles, two particle effects and the
win confetti are missing; the game skips them and plays everything else. See `Assets/_Project/CREDITS.md`.

## Architecture

Layers only look downwards: `Bootstrap -> UI -> App -> Core`, with `Infrastructure` for real services. Core holds the
rules in plain C# with no Unity code, and App talks to screens only through interfaces, so the whole game runs and is
tested without UI. See [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md).

## Tests

EditMode: 263 tests, all passing in Unity 6000.3.10f1.
