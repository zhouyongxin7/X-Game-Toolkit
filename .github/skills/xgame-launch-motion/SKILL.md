---
name: xgame-launch-motion
description: Polish and review the X-Game-Toolkit native C# WinForms startup splash, including the red HUD, X logo power-on reveal, title reveal, and transition into the main window.
---

# X Game Launch Motion

## Existing intro identity
The established direction is a black background, red HUD framing, a large X powering on, then “Game Toolkit” appearing character by character. The current splash duration is approximately 3.5 seconds and supports click/any-key skip. Preserve this identity while improving timing, hierarchy, polish, and rendering quality.

## Native implementation context
- Splash orchestration: `src/UI/Panel/Shell/SplashForm.cs`.
- Existing visual renderer: `src/UI/Motion/XGameToolkitCore.cs` and related partial files.
- Motion preferences and tokens: inspect `src/UI/Motion` and `src/UI/DesignSystem/Motion`.
- This is WinForms, not a browser. Do not introduce CSS, React, GSAP, or Web Animations API code.
- Reuse existing renderer, drawing primitives, theme tokens, and Stopwatch/WinForms Timer pattern.

## Motion direction
1. Opening: near-black field; a restrained red edge/HUD trace establishes the frame.
2. Power-on: the central X resolves from a controlled red energy trace into a crisp luminous mark; use one deliberate activation pulse, never rapid flashing.
3. Title: reveal “Game Toolkit” from left to right with a measured opacity/brightness rise; keep it readable.
4. Finish: HUD accents settle and the splash fades into the already-created main window.
5. Skip: click and any-key skip remain immediate and reliable.

## Timing and performance
- Keep the intro near its existing 3.5-second duration unless measured evidence supports a change.
- Use a monotonic Stopwatch timeline and existing timer cadence.
- Prefer cached pens/brushes and precomputed geometry. Avoid per-tick allocations, file/network I/O, expensive blur, or repeated bitmap resampling.
- Never block the UI thread. Do not add sleeps or synchronous waits.
- Ensure layout and animation scale correctly across DPI settings and window sizes.
- Respect reduced-motion preferences with a static or short-fade alternative.

## Regression safeguards
- Splash remains best-effort: any rendering exception must close the splash and allow the main window to appear.
- Preserve click/key skip, fade-out, startup-to-tray behavior (no splash when launched hidden), and main-window handoff.
- Do not modify app startup, system optimization, game scheduling, or recovery logic while polishing the intro.
- Add/update focused tests for timing/state transitions where feasible; run relevant public checks and build scripts.
- Review 100%, 125%, 150%, and 200% DPI where available.
- Clearly report visual changes and actual verification; do not claim unperformed tests or runtime screenshots.
