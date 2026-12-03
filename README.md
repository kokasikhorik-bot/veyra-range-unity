# Veyra Range — Unity prototype

**Engine: Unity 2022.3.62f1 LTS (4af31df58517), built-in rendering pipeline.**

This is the replacement Unity project. It contains no Godot dependency. The scene and C# implementation are prepared, and C# compilation against the installed Unity assemblies passed. **Local Unity execution is still blocked by activation. The project includes a GitHub Actions pipeline for Unity export, unsigned iOS compilation on a macOS/Xcode runner, Unity gameplay recording and Release publication. A successful CI run is required before an IPA or gameplay video is available. See CI.md.**

## Ready-made models
- Cesium Man: textured, skinned character with an existing walking animation, CC BY 4.0.
- Kenney Blaster Kit 2.1: two different weapon models and a supply crate, CC0.
- Download URLs, changes, and attribution are in THIRD_PARTY.md. Actual FBX/PNG assets are included.

These are stylized placeholder assets, not realistic finished human models. The source walk animation is imported; aiming, recoil, magazine movement and target falling are scripted prototypes. There is no ragdoll, bodycam IK, final hand animation, sound or advanced optics yet. No blood or dismemberment is included.

## Open in Unity
1. Add this folder as a project in Unity Hub.
2. Use Unity 2022.3.62f1 and an activated license under your own account. Do not send passwords in chat.
3. Wait for script and FBX import, then open Assets/Scenes/Range.unity and press Play.
4. If needed, use **Veyra → Create range scene** to regenerate the scene and build settings.

The range is generated from code when the scene starts; there is no title menu.

Desktop: WASD, mouse look, left mouse button to fire, right mouse button to aim, R to reload, Tab for arsenal, Esc for cursor. On mobile: left-side drag to move, upper-right drag to look, buttons for firing, aim and reload. The UI uses Screen.safeArea. Touch input and iPhone performance remain unverified.

Arsenal: two weapons, spawn crate, spawn mannequin, reset targets. Settings: impact sparks and camera motion, saved with PlayerPrefs. Hit reaction is a scripted synthetic-target fall and reset.

## Build and record
Linux preview, after license activation:
```sh
UNITY_EDITOR=/path/to/Unity ./Tools/build.sh linux
./Tools/record.sh
```
The recording command runs the actual Unity player in a deterministic 26-second demo and encodes its screenshots with ffmpeg. It requires a working graphical display. No previous Godot footage is supplied as Unity footage.

Unity menus: **Veyra → Build Linux preview**, **Veyra → Export iOS Xcode project**.

For iPhone, install the matching iOS Build Support module, then:
```sh
UNITY_EDITOR=/path/to/Unity ./Tools/build.sh ios
```
This exports an Xcode project to Builds/iOS. Copy the project to a Mac with a compatible Xcode/iOS SDK, then run:
```sh
./Tools/unsigned-ipa.sh
```
That script attempts an unsigned Xcode device archive and packages Payload/*.app into Builds/VeyraRange-unsigned.ipa. It has not been run here because this environment is Linux and Unity is not activated. An ordinary iPhone still requires valid signing before installation. This repository does not contain a fake IPA or a renamed ZIP presented as a build.

## Verification and blockers
- Ready-made assets downloaded and Cesium GLB converted to FBX in Blender.
- Runtime and Editor C# sources compiled against Unity 2022.3.62f1 managed assemblies using the editor's bundled Roslyn/Mono toolchain.
- A real `VeyraBuild.Linux` batch build was attempted. Unity stopped before project import due to the absent license.
- The iOS export was attempted with the iOS support module installed; see Validation for the result.
- Play mode, model import, camera framing, collision, touch, animation playback and native builds still need verification inside activated Unity.
- Repository: https://github.com/kokasikhorik-bot/veyra-range-unity
- GitHub Actions pipeline and activation status: see CI.md and the repository Actions runs.

Validation contains sanitized diagnostics. The scripts do not contain login credentials.
