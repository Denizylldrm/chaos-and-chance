# Project guardrails

- Never modify or overwrite raw image or FBX files under `Assets/_Project/Assets/UI-UX/` or `Assets/_Project/Animations/`.
- Change `CharacterController` height or center, ground snapping, or Diver backward-walk leg/IK logic only when explicitly asked.
- Never reintroduce `NOW PLAYING` text or change minimap/M-map icon behavior or how the emote wheel closes.
- Preserve existing achievement IDs and compatibility with saved player progress.
- Keep changes minimal and scoped. Preserve unrelated systems.
