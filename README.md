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

## GitHub Actions Android APK

`.github/workflows/android-apk.yml` runs on pushes to `main` and on **Actions → Android debug APK → Run workflow** from `main` only. There is no pull-request trigger, so Unity credentials are not exposed to untrusted PR code. Python project-contract checks gate two independent jobs: Unity EditMode tests and the Android Development build. A Unity test failure remains visible but does not prevent the APK build; each job uploads redacted diagnostics, and the APK is uploaded only after a successful build.

The build workflow pins GameCI unity-builder **v6.0.0** by commit and the GameCI CLI to **v0.1.77**, uses Editor image series `4`, and reads the exact Unity version from `ProjectVersion.txt`. The shared test script captures the Docker-based EditMode run and the diagnostic sanitizer scrubs the Unity credential values from all uploaded test/build logs and result files. GameCI's Ubuntu image build for Unity 6000.3.30f1 and its Android module [completed successfully on 2026-12-03](https://github.com/game-ci/docker/actions/runs/47094458336); image series 4 is selected because 6000.3.30f1 is published on that image series.

The **Android experimental test prerelease** workflow runs only when a version tag such as `v0.1.0-preview.1` is pushed; ordinary `main` pushes do not publish releases. It runs EditMode tests and the APK build as separate jobs. A test failure is reported and disclosed in the prerelease notes, while release publication still requires a nonempty APK that passes signature, package ID, minimum API 26, and target API 36 checks. The release attaches the APK and SHA-256 sidecar as persistent GitHub Release assets. This is a sideload test build, not a Play Store release.

Configure these GitHub Actions secret **names** in repository Settings → Secrets and variables → Actions:

- **Required:** `UNITY_EMAIL`, `UNITY_PASSWORD` — GameCI CLI v0.1.77 uses these for account-based Unity Personal activation when no serial or license file is supplied. The preflight checks only that these secret names are configured and never prints their values. A valid, available Unity Personal seat is still required; headless activation cannot answer an interactive two-factor/device-verification prompt.
- **Optional:** `UNITY_SERIAL` — provide it with the email/password secrets for a serial-based Unity Professional/Plus license.
- **Not required for the account-credential flow:** `UNITY_LICENSE`. The workflow does not pass a machine-bound `.ulf`; the CLI supports account-based activation directly.

The artifact is a Development APK signed with Unity's default debug key, not an unsigned binary and not a Play Store-ready release. Do not distribute it as a production build. No signing keys or release credentials are part of this repository.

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
- No Unity Editor, Android SDK/NDK/JDK, or connected physical Android device is installed in this workspace. Therefore no Unity batch-mode test, APK build, or device-performance result is claimed. To produce the first APK, configure the listed GitHub secrets, publish the workflow to `main`, and run it; then install it on representative Android 8+ devices and profile before treating compatibility or performance as verified.
- API 26 is the selected Android minimum; API 36 is the selected target. Raising the target or changing Unity versions later requires rechecking Unity's Android toolchain and testing the resulting artifact.
