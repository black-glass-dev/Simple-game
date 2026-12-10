import hashlib
import importlib.util
import json
import os
import re
import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class ProjectContractTests(unittest.TestCase):
    def test_editor_pin_and_android_support_are_explicit(self):
        version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text()
        self.assertIn("m_EditorVersion: 6000.3.30f1", version)
        self.assertIn("m_EditorVersionWithRevision: 6000.3.30f1 (2fdaaa454674)", version)
        settings = (ROOT / "Assets/Editor/ProjectSetup.cs").read_text()
        project_settings = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text()
        self.assertIn("AndroidApiLevel26", settings)
        self.assertIn("AndroidApiLevel36", settings)
        self.assertIn("AndroidMinSdkVersion: 26", project_settings)
        self.assertIn("AndroidTargetSdkVersion: 36", project_settings)
        self.assertNotIn("AndroidApiLevel23", settings)
        self.assertNotIn("AndroidApiLevel25", settings)
        self.assertNotIn("AndroidMinSdkVersion: 23", project_settings)
        self.assertNotIn("AndroidMinSdkVersion: 25", project_settings)
        self.assertIn("AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64", settings)
        self.assertIn("GraphicsDeviceType.OpenGLES3", settings)
        self.assertIn("UIOrientation.Portrait", settings)

    def test_main_scene_is_a_build_scene_and_has_a_valid_bootstrap_reference(self):
        scene_path = "Assets/Scenes/Main.unity"
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text()
        scene = (ROOT / scene_path).read_text()
        meta = (ROOT / (scene_path + ".meta")).read_text()
        script_meta = (ROOT / "Assets/Scripts/Bootstrap/GameBootstrap.cs.meta").read_text()
        scene_guid = re.search(r"guid: ([0-9a-f]{32})", meta).group(1)
        script_guid = re.search(r"guid: ([0-9a-f]{32})", script_meta).group(1)
        self.assertIn(f"path: {scene_path}", build_settings)
        self.assertIn(f"guid: {scene_guid}", build_settings)
        self.assertIn(f"guid: {script_guid}, type: 3", scene)
        self.assertTrue((ROOT / scene_path).is_file())

    def test_panel_rect_transform_assignments_use_image_rect_transform(self):
        ui = (ROOT / "Assets/Scripts/UI/GameUI.cs").read_text()
        self.assertIn("private Image AddPanel(", ui)
        self.assertNotRegex(ui, r"RectTransform\s+\w+\s*=\s*AddPanel\([^;\n]*\);")

    def test_audio_module_package_is_declared_for_ui_chimes(self):
        dependencies = json.loads((ROOT / "Packages/manifest.json").read_text())["dependencies"]
        self.assertEqual(dependencies.get("com.unity.modules.audio"), "1.0.0")
        assembly = json.loads((ROOT / "Assets/Scripts/UI/Saltwind.UI.asmdef").read_text())
        self.assertIn("Saltwind.Gameplay", assembly["references"])
        self.assertNotIn("UnityEngine.AudioModule", assembly["references"])
        ui = (ROOT / "Assets/Scripts/UI/GameUI.cs").read_text()
        for audio_type in ("AudioClip", "AudioSource"):
            self.assertIn(audio_type, ui)

    def test_packages_are_small_and_locking_ui_and_test_tools(self):
        dependencies = json.loads((ROOT / "Packages/manifest.json").read_text())["dependencies"]
        self.assertEqual(dependencies, {
            "com.unity.modules.audio": "1.0.0",
            "com.unity.test-framework": "1.4.6",
            "com.unity.ugui": "2.0.0",
        })

    def test_gameplay_rules_cover_invalid_full_board_and_order_paths(self):
        rules = (ROOT / "Assets/Scripts/Gameplay/MergeRules.cs").read_text()
        for contract in (
            "TryMoveOrMerge", "IsCellValid", "FindItemAt", "TryGenerate",
            "FirstEmptyCell", "TryDeliver", "IsBoardValid",
        ):
            self.assertIn(contract, rules)
        unity_tests = "\n".join(path.read_text() for path in (ROOT / "Assets/Tests/EditMode").glob("*.cs"))
        self.assertGreaterEqual(unity_tests.count("[Test"), 10)
        self.assertIn("CorruptLocalSaveFallsBackToFreshPlayableBoard", unity_tests)
        self.assertIn("CompletingAValidOrderAwardsCoinsExperienceAndRemovesTheItem", unity_tests)

    def test_local_save_and_player_loop_are_present(self):
        save = (ROOT / "Assets/Scripts/Gameplay/SaveService.cs").read_text()
        session = (ROOT / "Assets/Scripts/Gameplay/GameSession.cs").read_text()
        self.assertIn("JsonUtility.FromJson<GameSaveData>", save)
        self.assertIn("CurrentVersion", save)
        self.assertIn("RegenerateEnergy", save)
        for action in ("Generate()", "MoveOrMerge(", "Deliver(", "Restore(", "ClearOneSmallItem"):
            self.assertIn(action, session)

    def test_regular_ci_is_unity_free_and_does_not_build_or_publish(self):
        workflow = (ROOT / ".github/workflows/android-apk.yml").read_text()
        self.assertIn("branches: [main]", workflow)
        self.assertIn("pull_request:", workflow)
        self.assertIn("python3 -m unittest discover -s tests -v", workflow)
        self.assertNotIn("secrets.UNITY_", workflow)
        self.assertNotIn("game-ci", workflow)
        self.assertNotIn("release create", workflow)

    def test_on_demand_release_has_manual_and_tag_triggers_and_minimal_permissions(self):
        workflow = (ROOT / ".github/workflows/android-prerelease.yml").read_text()
        self.assertIn("workflow_dispatch:", workflow)
        self.assertIn("- 'apk-v*'", workflow)
        self.assertNotIn("branches: [main]", workflow)
        self.assertNotIn("pull_request:", workflow)
        self.assertIn("contents: read", workflow)
        self.assertIn("contents: write", workflow)
        self.assertIn('"$REF" != refs/heads/main', workflow)
        self.assertIn("^apk-v[0-9]{8}\\.[0-9]+\\.[0-9]+$", workflow)
        self.assertIn("git merge-base --is-ancestor", workflow)
        self.assertIn("needs: [validate-request, project-contracts]", workflow)
        self.assertIn("needs: [validate-request, project-contracts, editmode-tests, android-apk]", workflow)
        self.assertIn("needs.android-apk.result == 'success'", workflow)
        self.assertIn("needs.editmode-tests.result == 'failure'", workflow)
        self.assertIn("Unity EditMode tests failed", workflow)
        self.assertIn("run: bash scripts/verify-android-apk.sh", workflow)
        self.assertIn("id: verify-apk", workflow)
        self.assertIn("APK verification outcome: %s", workflow)
        verifier = (ROOT / "scripts/verify-android-apk.sh").read_text()
        self.assertIn("apksigner", verifier)
        self.assertIn("targetSdkVersion:'36'", verifier)
        self.assertIn("sdkVersion:'26'", verifier)
        self.assertIn("gh release create", workflow)
        self.assertIn("--prerelease", workflow)
        self.assertIn("release-assets/LanternsOfSaltwind-debug.apk", workflow)
        self.assertIn('sha256sum --check "$(basename "$checksum_file")"', workflow)
        self.assertIn("NR == 1 { print $1 }", workflow)
        self.assertIn("unity-editmode-test-results-and-logs", workflow)
        publisher = workflow.split("  publish-prerelease:", 1)[1]
        self.assertNotIn("secrets.UNITY_", publisher)
        permission_lines = publisher.splitlines()
        permission_index = permission_lines.index("    permissions:")
        self.assertEqual(permission_lines[permission_index + 1], "      contents: write")
        self.assertEqual(permission_lines[permission_index + 2], "    runs-on: ubuntu-latest")
        self.assertIn("UNITY_EMAIL", workflow)
        self.assertIn("UNITY_PASSWORD", workflow)
        self.assertIn("run: bash scripts/run-unity-android-build.sh", workflow)
        self.assertIn("run-unity-editmode-tests.sh", workflow)
        self.assertIn("collect-android-build-logs.py", workflow)
        self.assertIn('"$HOME"', workflow)
        self.assertLess(
            workflow.index("Collect Unity and Gradle text logs for redaction"),
            workflow.index("Record outcome and redact Unity build diagnostics"),
        )
        self.assertIn("Extracted Unity/Gradle/APK-verification failure block (redacted)", (ROOT / "scripts/write-unity-diagnostic-summary.py").read_text())
        self.assertIn("What went wrong", (ROOT / "scripts/unity_build_failure_diagnostics.py").read_text())
        self.assertIn("sudo -n chown -R", workflow)
        test_runner = (ROOT / "scripts/run-unity-editmode-tests.sh").read_text()
        self.assertNotIn("noCoverageEnabled", test_runner)
        self.assertIn("--dockerEnv=UNITY_LICENSING_CLIENT_PATH=/github/workspace/scripts/unity-licensing-client-wrapper.sh", test_runner)
        self.assertIn("Emit redacted Unity test diagnostic annotation", workflow)
        self.assertIn("Emit redacted Unity build diagnostic annotation", workflow)
        self.assertIn("`UNITY_EMAIL` and `UNITY_PASSWORD`", (ROOT / "README.md").read_text())

    def test_build_runner_uses_pinned_editor_and_redacts_captured_failure_output(self):
        runner = (ROOT / "scripts/run-unity-android-build.sh").read_text()
        self.assertIn('cli_version="v0.1.77"', runner)
        self.assertIn("ProjectSettings/ProjectVersion.txt", runner)
        self.assertIn("--engineVersion=${unity_version}", runner)
        self.assertIn("--targetPlatform=Android", runner)
        self.assertIn("--androidTargetSdkVersion=36", runner)
        self.assertIn("--androidExportType=androidPackage", runner)
        self.assertIn("--collectUnityLogs", runner)
        self.assertIn("--streamUnityLogs", runner)
        self.assertIn("tee -a \"$raw_log\"", runner)
        self.assertIn("redact-unity-artifacts.py", runner)
        self.assertIn("containerRegistryImageVersion=4", runner)
        self.assertIn('--customParameters="-logFile /github/workspace/artifacts/unity-build/unity-editor.log"', runner)
        self.assertIn('--streamUnityLogPaths="${project_root}/artifacts/unity-build/unity-editor.log"', runner)
        self.assertNotIn("--customParameters=-logFile\\\\", runner)
        self.assertIn("--dockerEnv=UNITY_LICENSING_CLIENT_PATH=/github/workspace/scripts/unity-licensing-client-wrapper.sh", runner)
        self.assertTrue((ROOT / "scripts/run-unity-android-build.sh").stat().st_mode & 0o111)
        self.assertTrue((ROOT / "scripts/unity-licensing-client-wrapper.sh").stat().st_mode & 0o111)

        redactor = (ROOT / "scripts/redact-unity-artifacts.py").read_text()
        summary = (ROOT / "scripts/write-unity-diagnostic-summary.py").read_text()
        for secret_name in ("UNITY_EMAIL", "UNITY_PASSWORD", "UNITY_SERIAL", "UNITY_LICENSE"):
            self.assertIn(secret_name, redactor)
        self.assertIn("[REDACTED]", redactor)
        self.assertIn("MAX_LOG_LINES", summary)
        self.assertIn("GITHUB_STEP_SUMMARY", summary)
        annotation = (ROOT / "scripts/emit-unity-diagnostic-annotation.py").read_text()
        self.assertIn("::notice title=", annotation)
        self.assertIn("escape_command_data", annotation)
        self.assertIn("MAX_DIAGNOSTIC_BYTES", annotation)
        self.assertIn("HEAD_LOG_LINES", annotation)
        self.assertIn("TAIL_LOG_LINES", annotation)
        self.assertIn("failure_indexes", annotation)
        self.assertIn("selected.update", annotation)

    def test_android_build_success_marker_requires_success_report_and_nonempty_apk(self):
        build = (ROOT / "Assets/Editor/AndroidBuild.cs").read_text()
        method = build.split("public static void BuildDebug()", 1)[1].split("private static bool IsFailureMessage", 1)[0]
        marker = 'Console.WriteLine("Build succeeded!");'
        self.assertEqual(build.count(marker), 1)
        self.assertIn('const string output = "build/Android/LanternsOfSaltwind-debug.apk";', method)
        self.assertIn("if (report == null)", method)
        self.assertIn("report.summary.result != BuildResult.Succeeded", method)
        self.assertIn("if (!File.Exists(output))", method)
        self.assertIn("if (apk.Length <= 0)", method)
        self.assertLess(method.index("if (report == null)"), method.index(marker))
        self.assertLess(method.index("report.summary.result != BuildResult.Succeeded"), method.index(marker))
        self.assertLess(method.index("if (!File.Exists(output))"), method.index(marker))
        self.assertLess(method.index("if (apk.Length <= 0)"), method.index(marker))
        self.assertNotIn("Build succeeded!", (ROOT / "scripts/run-unity-editmode-tests.sh").read_text())

    def test_apk_verifier_stages_checksum_in_release_assets(self):
        verifier = ROOT / "scripts/verify-android-apk.sh"
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            fake_bin = root / "bin"
            fake_bin.mkdir()
            docker = fake_bin / "docker"
            docker.write_text("#!/usr/bin/env bash\nprintf '%s\n' 'APK container checks passed'\n")
            docker.chmod(0o755)
            apk = root / "build/Android/test.apk"
            apk.parent.mkdir(parents=True)
            apk.write_bytes(b"verified APK fixture")
            env = os.environ.copy()
            env.update({
                "APK_PATH": "build/Android/test.apk",
                "GITHUB_WORKSPACE": str(root),
                "PATH": str(fake_bin) + os.pathsep + env["PATH"],
            })
            result = subprocess.run(
                ["bash", str(verifier)], cwd=root, env=env, capture_output=True, text=True
            )
            release_apk = root / "release-assets/LanternsOfSaltwind-debug.apk"
            checksum_file = root / "release-assets/LanternsOfSaltwind-debug.apk.sha256"
            expected_hash = hashlib.sha256(apk.read_bytes()).hexdigest()
            self.assertEqual(result.returncode, 0, result.stderr + result.stdout)
            self.assertEqual(release_apk.read_bytes(), apk.read_bytes())
            self.assertEqual(
                checksum_file.read_text(),
                f"{expected_hash}  LanternsOfSaltwind-debug.apk\n",
            )

    def test_apk_verifier_captures_and_retains_exact_tool_failure(self):
        verifier = ROOT / "scripts/verify-android-apk.sh"
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            fake_bin = root / "bin"
            fake_bin.mkdir()
            docker = fake_bin / "docker"
            docker.write_text("#!/usr/bin/env bash\nprintf '%s\n' 'Docker verification container started' '[ERROR] apksigner verify failed: fixture cause'\nexit 17\n")
            docker.chmod(0o755)
            apk = root / "build/Android/test.apk"
            apk.parent.mkdir(parents=True)
            apk.write_bytes(b"non-empty APK fixture")
            env = os.environ.copy()
            env.update({
                "APK_PATH": "build/Android/test.apk",
                "GITHUB_WORKSPACE": str(root),
                "PATH": str(fake_bin) + os.pathsep + env["PATH"],
            })
            result = subprocess.run(
                ["bash", str(verifier)], cwd=root, env=env, capture_output=True, text=True
            )
            diagnostic = (root / "artifacts/unity-build/apk-verification.log").read_text()
            extractor_path = ROOT / "scripts/unity_build_failure_diagnostics.py"
            spec = importlib.util.spec_from_file_location("unity_failure_diagnostics_apk", extractor_path)
            extractor = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(extractor)
            report = extractor.failure_report(root / "artifacts/unity-build")
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("[ERROR] apksigner verify failed: fixture cause", diagnostic)
        self.assertIn("exited with code 17", diagnostic)
        self.assertIn("verification failed", result.stdout)
        self.assertIn("APK verification failure", report)
        self.assertIn("fixture cause", report)

    def test_android_build_report_logs_failure_summary_steps_and_messages(self):
        build = (ROOT / "Assets/Editor/AndroidBuild.cs").read_text()
        for marker in (
            "BuildReport failed",
            "summary.result",
            "summary.totalErrors",
            "summary.totalWarnings",
            "report.steps",
            "LogType.Error",
            "Failing build step",
            "Step error/exception",
            "BuildPipeline.BuildPlayer threw an exception",
        ):
            self.assertIn(marker, build)
        self.assertIn("LogFailedBuildReport(report);", build)
        self.assertLess(build.index("LogFailedBuildReport(report);"), build.index("throw new BuildFailedException(\n                    \"Android debug APK build failed"))

    def test_unity_licensing_wrapper_protects_leading_at_credential_arguments(self):
        wrapper = ROOT / "scripts/unity-licensing-client-wrapper.sh"
        with tempfile.TemporaryDirectory() as temporary:
            temp = Path(temporary)
            mock_client = temp / "mock-client.sh"
            capture = temp / "args.txt"
            mock_client.write_text("#!/usr/bin/env bash\nprintf '%s\\n' \"$@\" > \"$CAPTURE_ARGS\"\n")
            mock_client.chmod(0o755)
            env = os.environ.copy()
            env["UNITY_LICENSING_CLIENT_REAL_PATH"] = str(mock_client)
            env["CAPTURE_ARGS"] = str(capture)
            subprocess.run(
                [str(wrapper), "--activate-all", "--username", "safe-user", "--password", "@private-value"],
                env=env,
                check=True,
                capture_output=True,
                text=True,
            )
            args = capture.read_text().splitlines()
        self.assertEqual(args, ["--activate-all", "--username=safe-user", "--password=@private-value"])

    def test_redactor_hides_licensing_argument_and_response_file_details(self):
        script = ROOT / "scripts/redact-unity-artifacts.py"
        spec = importlib.util.spec_from_file_location("unity_redactor", script)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        raw = (
            b"One or more errors occurred while parsing the command line arguments "
            b"(--username private-user --password private-password): Response file not found 'private-fragment', "
            b"Required argument missing for option: '--password'.\n"
            b"--username private-user --password private-password\n"
            b"[Licensing::Module] Successfully updated the access token private-token-value\n"
            b"Machine Id: private-machine-id\n"
        )
        clean = module.scrub(raw, [b"private-user", b"private-password"])
        for sensitive in (b"private-user", b"private-password", b"private-fragment", b"private-token-value", b"private-machine-id"):
            self.assertNotIn(sensitive, clean)
        self.assertIn(b"credential details redacted", clean)
        self.assertIn(b"access-token event redacted", clean)
        self.assertIn(b"Machine Id: [REDACTED]", clean)
        self.assertIn(b"--username [REDACTED] --password [REDACTED]", clean)

    def test_unity_diagnostic_excerpt_keeps_activation_errors_not_docker_pull_chatter(self):
        script = ROOT / "scripts/emit-unity-diagnostic-annotation.py"
        spec = importlib.util.spec_from_file_location("unity_diagnostics", script)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        lines = ["Requesting activation (personal)"]
        lines.extend(f"a1b2c3d4e5f6: Pulling fs layer" for _ in range(100))
        lines.extend(f"routine output {i}" for i in range(100))
        lines[70] = "Aborting batchmode due to failure: compiler errors"
        lines.extend(["Failure", "Please inspect the final report"])
        excerpt = module.log_excerpt(lines)
        self.assertIn("Requesting activation (personal)", excerpt)
        self.assertIn("Aborting batchmode due to failure: compiler errors", excerpt)
        self.assertIn("Please inspect the final report", excerpt)
        self.assertFalse(any("Pulling fs layer" in line for line in excerpt))

    def test_unity_failure_annotation_prioritizes_errors_and_fits_github_limit(self):
        script = ROOT / "scripts/emit-unity-diagnostic-annotation.py"
        spec = importlib.util.spec_from_file_location("unity_diagnostics_compact", script)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            (root / "unity-editor.log").write_text(
                "warning: native compiler reported failed file with format token %P\n" * 500
                + "FAILURE: Gradle task assembleDebug failed with an exception\n"
                + "Execution failed for task :launcher:packageDebug\n"
                + "routine shutdown chatter\n" * 20
            )
            excerpt = module.diagnostic_text(root)
        self.assertIn("FAILURE: Gradle task assembleDebug failed", excerpt)
        self.assertLessEqual(len(excerpt.encode("utf-8")), module.MAX_DIAGNOSTIC_BYTES + 100)
        escaped = module.escape_command_data(excerpt)
        self.assertIn("FAILURE: Gradle task assembleDebug failed", escaped)
        self.assertIn("%0A", escaped)
        self.assertNotIn("UNITY_DIAGNOSTIC_B64", escaped)

    def test_gradle_failure_extractor_keeps_task_what_went_wrong_and_unity_errors(self):
        script = ROOT / "scripts/unity_build_failure_diagnostics.py"
        spec = importlib.util.spec_from_file_location("unity_failure_diagnostics", script)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            (root / "gradle.log").write_text(
                "> Task :launcher:processReleaseResources FAILED\n\n"
                "FAILURE: Build failed with an exception.\n\n"
                "* What went wrong:\n"
                "Execution failed for task ':launcher:processReleaseResources'.\n"
                "> Android resource linking failed.\n"
                "* Try:\n--stacktrace\n"
                "Errors from xkbcomp are not fatal to the X server\n"
                "ULF license return error: cleanup file missing\n"
            )
            (root / "unity-editor.log").write_text(
                "UnityException: Android player build failed at post-processing.\n"
                "  at UnityEditor.BuildPipeline.BuildPlayer(...)\n"
            )
            report = module.failure_report(root, max_chars=7000)
        self.assertIn(":launcher:processReleaseResources", report)
        self.assertIn("* What went wrong:", report)
        self.assertIn("Android resource linking failed", report)
        self.assertIn("UnityException: Android player build failed", report)
        self.assertNotIn("xkbcomp", report.lower())
        self.assertNotIn("ULF license return", report)

    def test_build_summary_places_redacted_failure_block_before_generic_log_tail(self):
        script = ROOT / "scripts/write-unity-diagnostic-summary.py"
        spec = importlib.util.spec_from_file_location("unity_summary", script)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            (root / "gradle.log").write_text(
                "FAILURE: Build failed with an exception.\n\n"
                "* What went wrong:\n"
                "Execution failed for task ':app:processDebugResources'.\n"
                "> Android resource linking failed.\n"
            )
            (root / "build-outcome.txt").write_text("Unity build command outcome: failure")
            manifest = root / "external-build-logs/collection-manifest.json"
            manifest.parent.mkdir()
            manifest.write_text(json.dumps({
                "found_categories": ["editor-log", "bee-backend"],
                "missing_categories": ["services-config"],
                "copied_files": ["Editor.log"],
                "copied_bytes": 140,
            }))
            summary = module.summarize(root, "Unity Android diagnostics")
        self.assertIn("Found: editor-log, bee-backend", summary)
        self.assertIn("Missing: services-config", summary)
        self.assertIn("### Extracted Unity/Gradle/APK-verification failure block (redacted)", summary)
        self.assertIn("Execution failed for task ':app:processDebugResources'", summary)
        self.assertLess(summary.index("* What went wrong:"), summary.index("Redacted log tail"))

    def test_gradle_log_collector_copies_only_bounded_text_logs(self):
        script = ROOT / "scripts/collect-android-build-logs.py"
        spec = importlib.util.spec_from_file_location("collect_android_build_logs", script)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / "project"
            home = Path(temporary) / "home"
            (root / "Library/Bee").mkdir(parents=True)
            (root / "Temp/gradleOut").mkdir(parents=True)
            (root / "artifacts/unity-build").mkdir(parents=True)
            (home / ".config/unity3d").mkdir(parents=True)
            config = home / ".game-ci/assets/hash/unity-config/services-config.json"
            config.parent.mkdir(parents=True)
            config.write_text('{"licenseServerUrl":"https://private-endpoint.invalid"}')
            (home / ".config/unity3d/Editor.log").write_text("UnityException: player build failed")
            (root / "Library/Bee/bee_backend.log").write_text("Bee task failure")
            (root / "Temp/gradleOut/gradle-build.log").write_text("failure block")
            (root / "Temp/gradleOut/gradle-report.txt").write_text("What went wrong")
            (root / "Temp/gradleOut/app.apk").write_bytes(b"not a log")
            destination = root / "artifacts/unity-build/external-build-logs"
            manifest = module.collect(root, destination, home)
            self.assertEqual(
                set(manifest["found_categories"]),
                {"editor-log", "services-config", "bee-backend", "gradle-logs"},
            )
            self.assertEqual(manifest["missing_categories"], [])
            self.assertTrue((destination / "container-home/Editor.log").is_file())
            self.assertTrue((destination / "project/Library/Bee/bee_backend.log").is_file())
            self.assertTrue((destination / "project/Temp/gradleOut/gradle-build.log").is_file())
            self.assertTrue((destination / "project/Temp/gradleOut/gradle-report.txt").is_file())
            self.assertFalse((destination / "project/Temp/gradleOut/app.apk").exists())
            self.assertFalse(any(b"private-endpoint" in file.read_bytes() for file in destination.rglob("*.*")))
            note = destination / "container-paths/services-config.presence.txt"
            self.assertIn("Contents intentionally withheld", note.read_text())

    def test_mobile_board_supports_tap_controls_and_visible_energy_progress(self):
        game_ui = (ROOT / "Assets/Scripts/UI/GameUI.cs").read_text()
        game_session = (ROOT / "Assets/Scripts/Gameplay/GameSession.cs").read_text()
        item_input = (ROOT / "Assets/Scripts/UI/BoardItemDragHandler.cs").read_text()
        cell_input = (ROOT / "Assets/Scripts/UI/BoardCellDropTarget.cs").read_text()
        order_input = (ROOT / "Assets/Scripts/UI/OrderDropTarget.cs").read_text()
        self.assertIn("IPointerClickHandler", item_input)
        self.assertIn("ui.TapBoardItem(cell)", item_input)
        self.assertIn("ui.TapEmptyCell(cell)", cell_input)
        self.assertIn("ui.TapOrder(orderIndex)", order_input)
        self.assertIn("NOW TAP A MATCH, OPEN TILE, OR ORDER", game_ui)
        self.assertIn("merge the two matching pictures", game_session)
        self.assertIn("Deliver the matching picture to Neri", game_session)
        self.assertIn("Energy meter fill", game_ui)
        self.assertIn("+1 IN ", game_ui)
        self.assertIn("SaveService.RegenerateEnergy(data)", game_ui)

    def test_story_portrait_has_original_faces_and_lightweight_idle_motion(self):
        ui = (ROOT / "Assets/Scripts/UI/GameUI.cs").read_text()
        idle = (ROOT / "Assets/Scripts/UI/PortraitIdle.cs").read_text()
        self.assertIn("MARA", ui)
        self.assertIn("NERI", ui)
        self.assertIn("portraitBrows", ui)
        expressions = (ROOT / "Assets/Scripts/UI/PortraitExpression.cs").read_text()
        for emotion in ("Neutral", "Curious", "Delighted", "Worried", "Sad", "Determined", "Surprised"):
            self.assertIn(emotion, expressions)
        self.assertIn("WaitForSecondsRealtime", idle)
        self.assertIn("Mathf.Sin", idle)

    def test_asset_metadata_is_complete_and_has_unique_guids(self):
        guids = []
        for asset in (ROOT / "Assets").rglob("*"):
            if asset.name.endswith(".meta"):
                continue
            self.assertTrue(Path(str(asset) + ".meta").is_file(), f"Missing Unity metadata: {asset}")
        for meta in (ROOT / "Assets").rglob("*.meta"):
            match = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.MULTILINE)
            self.assertIsNotNone(match, f"Invalid Unity GUID in {meta}")
            guids.append(match.group(1))
        self.assertEqual(len(guids), len(set(guids)), "Unity asset GUIDs must be unique")

    def test_original_item_illustrations_are_used_in_all_item_hud_surfaces(self):
        ui = (ROOT / "Assets/Scripts/UI/GameUI.cs").read_text()
        catalog = (ROOT / "Assets/Scripts/Gameplay/GameData.cs").read_text()
        expected = {
            1: "Duneleaf",
            2: "TeaSprig",
            3: "TeaTin",
            4: "WarmCup",
        }
        for level, name in expected.items():
            sprite = ROOT / "Assets/Resources/Items" / f"{name}.png"
            meta = Path(str(sprite) + ".meta").read_text()
            self.assertTrue(sprite.is_file(), f"Missing item sprite: {name}")
            self.assertGreater(sprite.stat().st_size, 1000)
            self.assertIn("textureType: 8", meta)
            self.assertIn("alphaIsTransparency: 1", meta)
            self.assertIn(f'itemSprites[{level}] = Resources.Load<Sprite>("Items/{name}")', ui)
        for surface in (
            "Objective item illustration",
            "Requested item illustration",
            "Item illustration",
            "Dragged item illustration",
            "Duneleaf brew illustration",
            "Feedback item illustration",
        ):
            self.assertIn(surface, ui)
        self.assertNotIn("ItemMarks", catalog + ui)
        self.assertNotIn("order.Request", ui)
        self.assertIn("private Image feedbackIcon;", ui)

    def test_storybook_harbor_art_is_imported_as_a_small_compressed_sprite(self):
        ui = (ROOT / "Assets/Scripts/UI/GameUI.cs").read_text()
        meta = (ROOT / "Assets/Resources/SaltwindHarbor.png.meta").read_text()
        self.assertIn('Resources.Load<Sprite>("SaltwindHarbor")', ui)
        self.assertIn("textureType: 8", meta)
        self.assertIn("enableMipMap: 0", meta)
        self.assertIn("maxTextureSize: 1024", meta)
        self.assertIn("textureCompression: 2", meta)
        self.assertTrue((ROOT / "Assets/Resources/SaltwindHarbor.png").is_file())

    def test_generated_unity_and_apk_outputs_are_ignored(self):
        ignore = (ROOT / ".gitignore").read_text()
        for pattern in ("[Ll]ibrary/", "[Tt]emp/", "[Oo]bj/", "*.apk", "*.aab"):
            self.assertIn(pattern, ignore)


if __name__ == "__main__":
    unittest.main(verbosity=2)
