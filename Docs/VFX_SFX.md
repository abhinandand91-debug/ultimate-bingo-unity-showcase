# Power-up VFX and SFX

Rule: an effect must say what the power-up does, and must never cover something the player has to read.
Every effect hangs off a game event (`Core/Events/GameEvents.cs`), so the effects layer stays decoration only.

| Power-up | What it does | Visual (where, and why there) | Sound |
|---|---|---|---|
| Freeze | Holds the ball calls | Icy nova rings the live ball; icy screen edges fade in and snow drifts down the board for as long as the calls are held; when the ice melts it cracks into shards | Ice crackle plus glass (`freeze_crackle`); drips when it melts (`thaw`) |
| Shield | Blocks the next wrong tap | Mint outline hugs the board while armed; a block shatters it into stars and flashes mint | Metal "shing" when armed (`shield_up`); clang when it blocks (`shield_block`) |
| Multiplier | Score x4 for a while | Buff lands on the score pill; orange glow around it and flames rising from it for the whole duration; "x4" pops out | Rising power chord (`multiplier_on`) |
| Compass | Points out cells close to a line | Radar ring sweeps out from the board centre; each pointed cell answers with a ring, nearest first | Sonar ping and echo (`compass_ping`) |
| Reveal Next | Shows the next ball | Sparkle burst around the small "next ball" preview | Whoosh and two pings (`reveal`) |
| Golden Ball | Next ball is on the card, pays extra | Star poof above the button, gold burst on the live ball when it is called | Glittering run up the scale (`golden_chime`) as the ball lands |
| Free Daub | Marks cells on the best line | Button charges up, then orbs fly from it to each cell it marks; each cell lights up where its orb lands | One bubble pop per cell, three variants picked at random (`daub_pop_*`) |
| Auto Mark | Marks one called number | Button charges up; an orb flies to the marked cell | Quick zap into a pop (`automark_zap`) |
| Extra Time | Adds seconds | Heal nova on the round clock; "+15s" floats up from it | Tick-tock then rising chime (`extra_time`) |

## Ball call audio

A called ball now has three sounds, timed to the strip's motion: a whoosh while the ball is thrown in (`ball_whoosh`),
a thump when it lands (`ball_thump` layered with the kit's arrival sound), and three light ticks as the older balls hop
one slot along (`ball_shift`). The landing time is `AudioPresenter.BallLandSeconds`; keep it in step with
`BallStripView.throwSeconds`.

## Where things are

- Sounds: `Tools/GenerateSfx.py` (synthesised, deterministic) -> `Assets/_Project/Audio/Generated`; mapped in `CreateAudioLibrary`.
- Event -> sound: `App/Presenters/AudioPresenter.cs`. Event -> visual: `App/Presenters/EffectsPresenter.cs` -> `UI/EffectsView.cs`.
- Scene anchors (timer, score, next-ball preview, frost, shield outline, score glow) are wired in `BuildGameplayScreen`.

## Third-party assets worth considering

Check licence and current availability on the store page before importing; none of these are installed.

- Cartoon FX Remaster FREE (Jean Moreno): stylised, clean, mobile-friendly particles; a good match for this art style.
- Unity Particle Pack (Unity Technologies, free): general magic, sparkle and impact effects.
- Epic Toon FX: already in the project, but only a small subset of prefabs is imported (about 30).
- Kenney audio packs (CC0): already used for UI and casino sounds; the other Kenney packs (Interface, Digital Audio, Impact) are safe to add.
- Free Casual Game SFX Pack (Dustyroom): short casual-game sounds.
- Sonniss GDC game-audio bundles: large royalty-free libraries, good for real recordings of whooshes, ice and clocks.
- freesound.org and Mixkit: single sounds; check each sound's licence (CC0 vs attribution).
