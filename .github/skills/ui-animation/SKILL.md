---
name: ui-animation
description: Builds, reviews, and measures UI motion. Use when improving the X-Game-Toolkit startup intro, splash screen, transitions, or interaction feedback.
---

# UI Animation for X-Game-Toolkit

Use the upstream UI Animation playbook as motion-design guidance, adapted to this repository's native Windows desktop stack. Do not introduce web/CSS/React dependencies into this C# desktop application.

## Principles
- Animate only to communicate startup progress, brand identity, state changes, or spatial continuity.
- Keep startup fast: animation must never delay initialization or block the UI thread.
- Preserve the current startup sequence, update checks, initialization, error handling, and handoff to the main window.
- Use short, deliberate phases: background/brand reveal, wordmark/title reveal, subtle accent sweep, then clean transition to the main window.
- Prefer opacity and transform-like drawing changes; avoid expensive full-window blur, large per-frame bitmap allocations, and synchronous I/O in paint/timer callbacks.
- Use existing project rendering and animation abstractions before adding new dependencies.
- Respect Windows reduced-motion/accessibility preferences where practical; provide a static/shortened path.
- Ensure DPI scaling, high-contrast readability, and graceful behavior on low-end GPUs.
- Stop timers, dispose temporary graphics/resources, and detach handlers when the splash closes.

## Workflow
1. Identify the existing splash/intro implementation and all call sites before editing.
2. Trace its lifecycle and confirm which work occurs before, during, and after the animation.
3. Capture or describe the current sequence; preserve recognizable brand assets and wording unless asked otherwise.
4. Review the existing motion code and design tokens; avoid duplicate animation systems.
5. Propose a small sequence with explicit phase timings and easing; keep total presentation brief and do not hold the main window hostage.
6. Implement in the repository's current framework and coding conventions.
7. Test cold start, warm start, fast close/reopen, initialization failure, DPI changes, reduced motion, and timer/resource cleanup.
8. Verify no regression to startup, update, recovery, or main-window behavior.

## X-Game Toolkit visual direction
- Dark graphite/black foundation, restrained electric red and cool cyan accents.
- Premium futuristic glass surfaces: translucent layered panels, fine edge highlights, controlled reflections, soft depth.
- Keep the X mark and existing product identity central; avoid generic gaming HUD clutter.
- Motion should feel precise and confident, not noisy: no constant pulsing, excessive particles, long logo spins, or gratuitous shake.
- Use a clear hierarchy: logo mark → X-Game Toolkit wordmark → concise status/progress → main application.

## Review checklist
- [ ] Startup work remains asynchronous/non-blocking.
- [ ] Animation has a clear purpose and short duration.
- [ ] Main window appears as soon as initialization permits.
- [ ] Reduced-motion/static fallback exists.
- [ ] DPI and window scaling remain correct.
- [ ] No flicker, tearing, stale frames, or timer leaks.
- [ ] Existing startup/update/error paths are unchanged.
- [ ] Build and relevant tests pass.
