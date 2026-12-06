---
name: ui-design-director
description: Improve the existing X-Game-Toolkit Windows desktop UI with a restrained futuristic liquid-glass visual system while preserving its native C# WinForms architecture and all behavior.
---

# UI Design Director — X-Game-Toolkit

## Project context
- Native C# Windows desktop application for game tools and system optimization.
- Stay within the existing WinForms architecture. Do not migrate to WPF, Electron, web UI, or add a framework for visual-only changes.
- Visual direction: futuristic technology, dark graphite/black foundation, restrained red accents, liquid-glass layered surfaces. Preserve the recognizable X Game identity.
- Inspect `src/UI/DesignSystem`, `src/UI/Controls`, `src/UI/Workspace`, `src/UI/Panel`, `src/UI/Motion`, and tests before editing.

## Non-negotiable safeguards
1. Preserve all existing features, settings, persistence formats, system operations, game/process scheduling, rollback and recovery behavior.
2. Do not alter privileged system operations or backend logic during a visual redesign.
3. Prefer existing controls, theme tokens, drawing helpers, DPI utilities, and motion infrastructure.
4. Keep compatibility with supported Windows versions and current build scripts.
5. Glass surfaces must retain readable contrast; provide opaque fallbacks where transparency is unsupported.
6. Respect reduced-motion preferences. Avoid sustained CPU/GPU-heavy blur, particles, or shimmer.
7. Do not remove or rename public APIs, settings keys, persisted fields, or resource identifiers without an explicit migration plan.

## Workflow
1. Inspect target screen, call sites, related tokens, control lifecycle, and tests.
2. Identify the smallest safe set of files to change.
3. Reuse semantic colors, typography, spacing, radii, shadows, and motion tokens.
4. Use restrained translucency, subtle edge highlights, and clear depth; do not sacrifice text readability.
5. Keep dense utility screens clear: primary actions, live state, diagnostics, and secondary details must remain distinguishable.
6. Implement in small, reviewable changes. Avoid unrelated rewrites and new dependencies.
7. Verify build, relevant tests, DPI scaling, keyboard navigation, focus visibility, contrast, and reduced-motion behavior.
8. Report exact changed files and what was actually built/tested. Never claim runtime or screenshot verification unless performed.

## Visual quality bar
- Precise, premium, futuristic; avoid generic neon-template styling.
- Dark graphite base with controlled red highlights and limited secondary colors.
- Glass panels should be sufficiently opaque for long sessions.
- Avoid excessive glow, broad blur, constant shimmer, noisy particles, and gratuitous animation.
- Prefer short, purposeful micro-interactions; follow existing project motion tokens when available.
