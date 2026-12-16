# Architecture — AR Küre Avı (AR Orb Hunt)
> Project: **AR Küre Avı (AR Orb Hunt)** · Repository: https://github.com/FenerHotspur/ar-kure-avi · Default branch: `main` · Docs written 2026-12-17 during the GitHub migration.

## Stack
Unity 6000.6.9f1, Built-in render pipeline, AR Foundation + ARCore + Input System (installed by the setup menu), C#.

## Components / folders
- Assets/Scripts/OrbHuntGame.cs — game loop, input, spawn, score, sound, UI (OnGUI)
- Assets/Scripts/Orb.cs — single orb
- Assets/Editor/ARKureAviSetup.cs — "AR Kure Avi" setup menu
- README.md — full setup (Turkish)

## Key decisions
- Built-in RP (no AR background renderer feature needed)

## Sensitive areas
- —
