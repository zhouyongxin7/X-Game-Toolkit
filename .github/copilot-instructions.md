# GitHub Copilot instructions

For UI work, read the relevant skill before editing:
- `.github/skills/ui-design-director/SKILL.md`
- `.github/skills/xgame-launch-motion/SKILL.md` whenever changing the startup splash or intro animation.

Project constraints:
- Native C# Windows desktop application. Preserve the existing WinForms architecture and design system.
- Visual direction: futuristic technology with restrained liquid-glass surfaces, dark graphite base, and controlled red accents. Retain X Game identity.
- Startup intro identity: black background, red HUD frame, large X powers on, “Game Toolkit” reveals character by character.
- Preserve all existing features, settings, system operations, recovery paths, startup-to-tray behavior, click/key skip, and fail-open splash behavior.
- Keep changes on the feature branch; do not modify `main` directly.
- Prefer existing controls, theme tokens, rendering helpers, and tests. Avoid unnecessary dependencies.
- Run relevant build/tests and clearly state what was and was not verified.
