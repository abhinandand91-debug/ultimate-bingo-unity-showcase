# Swip integration (branch `swip_webgl`, built on `playswip_bingo`)

The game runs inside the Swip feed as a WebGL build in an iframe.

- `Assets/_Project/Scripts/Swip/` (`Swip.Bridge`): `SwipBridge` reports `SWIP_STARTED`, `SWIP_SCORE`, `SWIP_GAME_OVER` to the feed and receives `SWIP_STATE_CHANGE` (pause/resume) and `SWIP_RESTART`. `Assets/Plugins/WebGL/SwipBridge.jslib` is the browser side. Outside WebGL every call is a no-op; `SwipBridge.EmbeddedOverride` lets tests/editor pretend to be embedded.
- Embedded behaviour (`SwipBridge.IsEmbedded`): the game starts at once (no menu), the pause button is hidden, no result dialog is shown (the feed draws game over), `SWIP_RESTART` starts a new game, content stays out of the feed's top/bottom bands (`SwipLayout`, applied in `SafeAreaLayout`), analytics/consent/shop/tutorial are off.
- WebGL: the IAP assembly is Android/iOS/Editor only; analytics is a null service on WebGL.
- Build: menu **Build > WebGL (Swip)** (applies the player and import settings, then builds to `Builds/WebGL`, which is not committed). **Build > Apply Swip WebGL Settings** applies only the settings. Template: `Assets/WebGLTemplates/Swip/index.html`.
- Verified (Unity 6000.3.10f1, WebGL module installed): the build succeeds at 9.7 MB Brotli-compressed (wasm 6.3 MB, data 3.6 MB) and runs in a browser inside an iframe: it starts at once and posts `SWIP_STARTED` and `SWIP_SCORE`, `SWIP_RESTART` starts a new game, pause/resume messages are accepted. Not yet verified: `SWIP_GAME_OVER` in a real browser (covered by PlayMode tests), a phone, and the Capacitor app.
- Size settings applied by the build tool: Code Optimization "Disk Size (LTO)", splash and Unity logo off, textures capped at 512 with ASTC, TextMeshPro example font moved out of Resources (`Assets/TextMesh Pro/NotShipped`).
