---
name: unity-development
description: "Use for Chaos and Chance C# gameplay, player movement, character controllers, camera behavior, or gameplay animations. Use unity-ui-localization for interface-only work and the Unity MCP skill when Editor automation is needed."
---

# Unity development

Start with the entry point for the requested behavior under `Assets/_Project/Scripts/`.

- Movement, controller calls, and player animation triggers live in `Player/PlayerMovement.cs`.
- Camera behavior and camera shake live in `Player/CameraController.cs`. Trace the camera and movement call sites for input or orientation changes that span both.
- For gameplay animation, locate the C# trigger or parameter and inspect its binding on the affected Animator. Use the parameter names and types declared by that controller.
- For gameplay events linked to achievements, trace the call into `Core/AchievementService.cs` and consult `Core/AchievementCatalog.cs` if the event references an achievement ID.

## Validate the affected path

- Check the counterpart that consumes a changed value, such as the Animator parameter, movement state, or camera input.
- For movement or animation, exercise the affected transition and one adjacent transition when Play Mode is warranted. Use the target character and scene relevant to the request.
- For changes to serialized Animator, scene, or prefab bindings, use Unity Editor or the existing Unity MCP skill and inspect the affected object after the edit.
- For timing or movement changes, identify whether the affected logic runs in Update, FixedUpdate, or Animator callbacks before changing when it executes.
