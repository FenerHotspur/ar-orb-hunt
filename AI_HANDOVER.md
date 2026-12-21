# AI_HANDOVER — AR Küre Avı (AR Orb Hunt)

> Project: **AR Küre Avı (AR Orb Hunt)** · Repository: https://github.com/FenerHotspur/ar-orb-hunt · Default branch: `main` · Docs written 2026-12-17 during the GitHub migration.

This file is written for any AI assistant (ChatGPT, Gemini, Claude, …) or human developer taking over. It is self-contained: you do not need previous chat history.

## 1. What the project does
Android AR prototype: look around with the phone camera and tap coloured orbs floating in the air; 60-second rounds, gold orbs, streak bonus, best score saved.

## 2. Technology and architecture (short; details in ARCHITECTURE.md)
Unity 6000.6.9f1, Built-in render pipeline, AR Foundation + ARCore + Input System (installed by the setup menu), C#.

Repository layout:
- Assets/Scripts/OrbHuntGame.cs — game loop, input, spawn, score, sound, UI (OnGUI)
- Assets/Scripts/Orb.cs — single orb
- Assets/Editor/ARKureAviSetup.cs — "AR Kure Avi" setup menu
- README.md — full setup (Turkish)

## 3. Current status
**Works (as recorded by the project files; re-verify before relying on it):**
- Prototype per README; editor play with mouse

**Does not work / known problems:**
- UI uses OnGUI (to be moved to uGUI/UI Toolkit)
- Files were written before Unity was opened; compile not re-verified

## 4. Install, build, run
1. See README.md: open in Unity Hub, menu AR Kure Avi > 1) install packages > 2) Android settings + scene > 3) enable ARCore.

## 5. Test
- Manual (editor + ARCore phone).

CI: No CI (engine needs a licensed desktop install); see TESTING.md.

## 6. Next tasks (in order)
1. Open in Unity, fix any compile errors
2. Move UI to UI Toolkit

## 7. Important decisions already taken
- Built-in RP (no AR background renderer feature needed)

## 8. Do not change without understanding the dependencies
- —

## 9. What is NOT in this repository (and why)
- Library/, Logs/, UserSettings/

## 10. History
One snapshot commit. (Not the same project as the AR repo, which is a React/Three.js game.)

## 11. Rules for whoever continues
- The owner (GitHub: FenerHotspur) makes product decisions; ask before purchases, publishing, deleting, or changing visibility.
- Work on a branch, open a pull request, describe what you tested. Never force-push the default branch.
- Never commit secrets: keystores, passwords, API keys, Plex tokens, `.env` files, `local.properties`.
- Keep this file, PROJECT_STATUS.md and CHANGELOG.md updated in the same pull request as the change.
- A successful command is not proof: re-read/re-run to verify, and write down what was not tested.
