# Simple-game — Lanterns of Saltwind

**Lanterns of Saltwind** is the working title for an original, portrait-first coastal merge story. On the fictional island of Saltwind, Mara is helping restore the storm-worn Lantern Room, a neighborhood tea house and harbor gathering place. Her friend Neri has noticed that the old lighthouse logbook is missing. Neighbors bring small tea orders; each delivery helps reopen the room and uncovers another clue. The characters, story, dialogue, and interface here are original. The title and application identity are easy to change before production.

This repository now contains a playable first slice assembled from Unity UI and tiny generated interface shapes/chimes. It intentionally has no copied game art, third-party game assets, ads, purchases, analytics, network calls, or runtime plugins. The visual treatment is a replaceable placeholder, not final hand-painted production art.

## Play the slice

1. Open the project with the exact Unity Editor version below and open `Assets/Scenes/Main.unity`.
2. Press **Play** in the Editor, or build/install an Android development APK.
3. A local session starts with two matching Duneleaf items and two achievable harbor orders.
4. Drag one Duneleaf onto its twin to merge it into a Tea sprig. Drag the Tea sprig onto Neri's order; tap the kettle to create a fresh Duneleaf for Pella's order.
5. Complete both orders, then choose **Sea-glass** or **Coral** paint to visibly restore the Lantern Room. The choice recolors the board and unlocks a new customer order and a lighthouse-logbook clue.
6. Continue merging up to a Warm cup, fulfil the new order, and follow the next objective. Tap **GOT IT** on a story note to dismiss it without interrupting board play.

**Touch controls:** tap the kettle to spend one energy and make a level-one item; drag equal items together to merge, drag an item to an empty tile to move it, or drag an exact requested item to an order card to deliver it. `CLEAR 1` removes one lowest-level item for free if the board is crowded. Energy regenerates at one point every two minutes, up to 12. Progress is saved locally, including board items, energy/timer, shells, XP, order/task completion, and story position. Missing or malformed saves start a fresh playable board; pause/background and quit save progress.

## Unity and Android baseline

- **Pinned Editor:** Unity **6000.3.30f1** (Unity 6.3 LTS; changeset `2fdaaa454674`). This is the latest 6.3 LTS patch available on 2026-12-08. It is pinned in `ProjectSettings/ProjectVersion.txt` and the same Ubuntu Android image series 4 is selected in CI. GameCI's Ubuntu editor-image build for 6000.3.30f1, including its Android module, completed successfully on 2026-12-03.
- **Android minimum and target:** minimum **API 26 (Android 8.0)**; target **API 36 (Android 16)**. API 36 is listed as a valid target in Unity 6.3's Android support documentation. Android 6 and 7 are **not supported** by this project. API 36 is also the current Google Play target requirement for new phone apps and updates.
- **Unity support:** Unity 6.3 is the current LTS stream; [Unity's published support policy](https://unity.com/releases/unity-6/support) lists support through December 2027. Verify the policy again before a production release.
- **Android modules for local builds:** install **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** from Unity Hub for this exact Editor. Use Unity's bundled tools in Preferences → External Tools. [Unity's supported dependency table](https://docs.unity3d.com/6000.3/Documentation/Manual/android-supported-dependency-versions.html) lists SDK Build Tools **36.0.0**, Android command-line tools **21.0**, Platform Tools **37.0.1**, NDK **r27c (27.2.12479018)**, and OpenJDK **17** for Unity 6000.3.28f1 and later. GameCI image series 4 supplies the matching Android Editor module.
- **Player configuration:** portrait-only; placeholder app ID `com.blackglass.saltwind`; version `0.1.0`; min API **26**; target API **36**; IL2CPP; ARMv7 and ARM64; OpenGL ES 3 only; ETC2 texture compression (no ASTC-only requirement); Unity's built-in debug signing for the development APK. The app ID, company, title, and version are configured in `Assets/Editor/ProjectSetup.cs`.
- **Device assumptions:** Android 8/API 26 or later is the declared minimum, with GLES3 and ARMv7/ARM64 architectures selected. Installation, runtime behavior, memory use, and frame rate have **not** been verified on physical devices; the min API setting is not a compatibility test.

## Open, test, and build locally

1. Install Unity **6000.3.30f1** through Unity Hub with Android Build Support, SDK/NDK Tools, and OpenJDK.
2. Open this repository's root as the Unity project. `Assets/Scenes/Main.unity` is enabled in Build Settings.
3. Run **Window → General → Test Runner → EditMode → Run All** to execute the merge, invalid-drop, full-board, order, and corrupt-save tests.
4. For a local APK, select **File → Build Profiles → Android**, enable **Development Build**, then build the enabled scene. Or run the editor build method `LanternsOfSaltwind.Editor.AndroidBuild.BuildDebug` in batch mode: `"/path/to/Unity" -batchmode -quit -projectPath "$PWD" -executeMethod LanternsOfSaltwind.Editor.AndroidBuild.BuildDebug -logFile -`. It writes `build/Android/LanternsOfSaltwind-debug.apk` as a Development/Allow Debugging APK. It is for direct testing, not store release; no production keystore or release signing is configured.
5. The independent repository checks can be run without Unity using `python3 -m unittest discover -s tests -v`.

## Android performance and compatibility

- The app is a single screen-space UI canvas with no 3D camera, HDR, real-time lighting, post-processing, or third-party runtime packages. It uses one original generated coastal illustration (768×1376) in a hand-painted storybook style; Unity imports it as a Sprite with mipmaps disabled, a 1024-pixel cap, and ETC2 RGB4 Android compression. The shared rounded UI shapes are small runtime-generated textures. No ASTC-only dependency is used.
- Board items redraw only after a state change. Per-frame work is limited to the Escape-key check; breathing, blinks, and brief reaction pulses use lightweight unscaled coroutines. Short synthesized chimes avoid bundled audio assets.
- A coarse system-RAM heuristic caps devices reporting at most 2 GB at 30 FPS and allows up to 60 FPS above that. This sets a target, **not** stable-FPS evidence or a performance guarantee.
- Physical-device compatibility/performance on Android 8+ remains unverified. The API 26 minimum and selected ARM/GLES3 settings do not replace device testing.

## On-demand Android APK Releases

After the one-time setup, the request is simply: **“Build the APK and put it in Releases.”** The preferred path is **Actions → Build and release Android APK → Run workflow** on `main`. It builds only on that manual request; ordinary code pushes run only Unity-free repository contract checks. If workflow dispatch is unavailable, push a unique version tag matching `apk-vYYYYMMDD.RUN.ATTEMPT` (for example, `apk-v20261208.123.1`) to a commit already on `main`. Never reuse a tag or Release.

The on-demand workflow runs the Unity EditMode suite and Android APK build as independent jobs, with tests remaining visible. If tests fail but the APK independently builds and passes signature, package ID, minimum API 26, and target API 36 checks, it can publish only a clearly labelled experimental/test prerelease whose notes disclose the failure. The publisher job alone has `contents: write`; the Unity jobs use read-only permissions. Pull-request checks never reference Unity secrets.

The build uses the exact editor version pinned in `ProjectSettings/ProjectVersion.txt` (Unity **6000.3.30f1**) and Android image series 4. `UNITY_EMAIL` and `UNITY_PASSWORD` must be configured as repository Actions secrets; optional `UNITY_SERIAL` is supported. Values are supplied to GameCI by reference and redacted from diagnostic artifacts and annotations. See the workflow logs for bounded redacted diagnostics; test failure is never converted to success or hidden.

A successful run publishes the actual `.apk` and a `.sha256` sidecar as persistent GitHub Release assets. It is a Unity Development APK signed with Unity's default debug key, intended for sideload testing—not a Play Store/production build. Physical-device installation and compatibility are not verified by CI. To install, download the APK from the Release asset and allow installation from the browser/files app when Android prompts.

## Project layout

```text
Assets/
  Editor/                 Android build method and enforced Android/player settings
  Scenes/Main.unity       Enabled runtime-bootstrap scene
  Resources/               Original compressed coastal background sprite
  Scripts/Bootstrap/      Startup and app pause/resume lifecycle
  Scripts/Gameplay/       Data, deterministic merge rules, local save, session logic
  Scripts/UI/             Responsive safe-area UI, drag/drop and feedback
  Tests/EditMode/         Unity NUnit tests for rules, orders and corrupt saves
Packages/                 Minimal uGUI and Unity Test Framework dependencies
ProjectSettings/          Pinned Editor, Player Settings and build scene list
.github/workflows/        Pinned, secret-safe Android APK workflow
tests/                    Unity-free repository contract checks
```

## Prototype limits and next steps

- The coastal background is an original generated illustration in a hand-painted storybook style. Mara/Neri portraits, board pieces, and typography remain lightweight procedural placeholders; both characters have distinct palettes, readable expressions, idle breathing/blinks, and a subtle reaction tilt on successful deliveries, merges, and restoration. Replace these with original illustrated assets and a tested atlas/import profile as the slice grows.
- The story is a short vertical-slice setup, not a complete mystery; only one simple restoration choice is implemented.
- Device compatibility, touch ergonomics, accessibility, stable 30/60 FPS, memory, battery use, API 36 behavior, and builds/installations on Android 8+ have not been physically tested here. Android 6 and Android 7 are outside the declared minimum and are not supported.
- No Unity Editor, Android SDK/NDK/JDK, or connected physical Android device is installed in this workspace. Local Unity batch-mode tests, APK builds, and device-performance results are not claimed unless a successful GitHub Actions run and Release asset have been verified. Install successful test APKs on representative Android 8+ devices and profile before treating compatibility or performance as verified.
- API 26 is the selected Android minimum; API 36 is the selected target. Raising the target or changing Unity versions later requires rechecking Unity's Android toolchain and testing the resulting artifact.
