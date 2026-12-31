---
name: unity-ui-localization
description: "Use for Chaos and Chance menus, Canvas or TextMeshPro interfaces, UI animations, and localization. Use unity-development for gameplay or character animation with no UI change."
---

# Unity UI and localization

Find the affected screen or string under `Assets/_Project/Scripts/`.

- Start at `Managers/MainMenuController.cs` for main menu behavior and `UI-UX/UIManager.cs` for shared UI behavior.
- Use `Managers/LocalizedText.cs` to trace a displayed string to its key. Update translations through `Managers/LocalizationManager.cs` or its achievement-specific partial, `Managers/LocalizationManager.Achievements.cs`, when that is where the key is defined.
- Start at `UI-UX/UISpriteSheetAnimator.cs` for interface sprite sequences. Inspect the affected component's frame and playback settings before editing shared code.
- For theme or layout work, check whether the affected screen is wired by `UI-UX/ChaosChanceUIThemeInstaller.cs` before deciding where to make the edit.

## Validate the affected screen

- For translated text, check that the key resolves when the screen opens and when the language changes. Check a representative long translation for wrapping or clipping when layout is affected.
- For UI animation, check the affected open, playback, or close transition, including the state after reopening when relevant.
- For serialized UI changes, inspect the affected RectTransform, TMP component, and event bindings in Unity.
- For UI input changes, exercise the affected control through the same menu entry point and input method covered by the request.
