# Dancing Skeleton

**by Ayvex Interactive**

### ▶ [Play in your browser](https://ayan-9.github.io/dancing-skeleton/)

A 3D adventure in the Temple of the Golden Crown. Sir Rattleton, the skeleton guard, doesn't fight intruders: he challenges them to dance-offs. Collect musical notes and ancient keys, win dance battles to learn the royal moves, beat Sir Rattleton in the Grand Dance-Off, take the crown, and escape before the temple collapses.

## Controls
- **Keyboard/mouse:** WASD move, mouse camera, Shift run, Space jump, E interact, hold Tab for the Move Book, Esc for Settings
- **Dance battles:** arrow keys (or WASD) in the order shown
- **Phone/tablet:** on-screen joystick, drag to look, JUMP / USE / RUN / BOOK buttons
- Gamepad supported

## Building
Unity **6000.3.24f1** (URP).
- Open the project, run `Dancing Skeleton > Rebuild All Scenes`, then open `Assets/DancingSkeleton/Scenes/MainMenu.unity` and press Play
- Windows build: `File > Build Profiles`, or batch method `DancingSkeleton.EditorTools.SceneBuilder.BuildPlayerOnly`
- Web: `Dancing Skeleton > Build for Web (Vercel)` → `Builds/WebGL`, then `.\publish-web.ps1` to publish to GitHub Pages
