# Project guardrails

- Never modify or overwrite raw image or FBX files under `Assets/_Project/Assets/UI-UX/` or `Assets/_Project/Animations/`.
- Change `CharacterController` height or center, ground snapping, or Diver backward-walk leg/IK logic only when explicitly asked.
- Never reintroduce `NOW PLAYING` text or change minimap/M-map icon behavior or how the emote wheel closes.
- Preserve achievement IDs, saved progress and PlayerPrefs compatibility.
- Protect unrelated gameplay, movement, animations, IK, physics, ground alignment, assets, UI, audio, languages, localization keys, layouts, multiplayer, networking and synchronization.
- Preserve scene and prefab references, GUIDs, .meta files, Inspector assignments and serialized data.
- Get approval before renaming or moving assets, scripts, classes or serialized fields, deleting assets or working functionality, installing, removing or updating packages, or changing Unity versions, render pipelines, builds or Steam settings.
- Protect all working-tree changes. Never overwrite collaborator work. Require explicit authorization to commit, push, publish, merge, switch branches, reset, revert, stash, clean, discard changes or run destructive Git operations.

## Scope

- Implement only the explicit request and necessary details. Suggestions grant no authority. Skip unsolicited features, fixes, cleanup, optimization, refactors and redesigns. Briefly report unrelated bugs or improvement opportunities.
- Stop and explain guardrail conflicts. Explain out-of-scope dependencies and get approval before changing them. Otherwise ask only when a missing decision materially affects correctness or safety.

## Context and execution

- Keep one focused conversation per independent task. Group related fixes. Read prior chats only on explicit request.
- Identify the goal and constraints. Use targeted searches before opening files. Inspect relevant sections, Unity objects and Git changes read-only before editing. Load only relevant skills for detailed guidance.
- Reuse verified findings. Reread unchanged files only for necessary validation. Scan the full repo only on explicit request or genuine necessity. Inspect generated folders (Library, Temp, Logs, obj) only for a specific diagnosis.
- Batch independent reads when practical. Avoid redundant calls, large outputs, unnecessary screenshots, plans, scripts, documentation and reports.
- Use Unity MCP only when needed for Editor inspection, serialized assets, compilation, Play Mode or visual checks. Target relevant hierarchy, components and Console entries.
- Use subagents, extra model calls, external research, asset generation or paid APIs only when necessary and authorized. Obtain prior approval for paid APIs and generation services.
- Reuse existing systems. Make the smallest correct, maintainable edit. Prefer targeted changes over script replacement.
- Match reasoning to need. Recommend Low for simple work, Medium for standard Unity tasks and High only when complexity warrants it, such as difficult networking, serialization or architecture issues. Never change settings automatically or claim unsupported or unverified changes. Protect correctness, safety and essential validation.

## Validation and completion

- Check affected behavior and related regressions. Verify C# compilation and relevant Console errors when possible. Check affected scene, prefab and UI references and behavior. Use Play Mode when necessary and safe. Skip unrelated full-project tests.
- Fix introduced errors within scope. Reassess after two failed attempts before retrying. Avoid retry or review loops. If targeted validation repeatedly fails, report the blocker and stop before expanding scope.
- Review the targeted Git diff for unrelated changes. Stop once the request is complete and adequately validated.
- Reply briefly in Turkish with changes, files, verified results, untested assumptions and any blockers. Avoid repetition and unsolicited next steps.
