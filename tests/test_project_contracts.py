import json
import re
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

    def test_packages_are_small_and_locking_ui_and_test_tools(self):
        dependencies = json.loads((ROOT / "Packages/manifest.json").read_text())["dependencies"]
        self.assertEqual(dependencies, {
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

    def test_ci_is_manual_and_main_only_with_pinned_gameci_and_secret_preflight(self):
        workflow = (ROOT / ".github/workflows/android-apk.yml").read_text()
        self.assertIn("branches: [main]", workflow)
        self.assertIn("if: github.event_name == 'push' || github.ref == 'refs/heads/main'", workflow)
        self.assertIn("workflow_dispatch", workflow)
        self.assertIn("game-ci/unity-test-runner@32e57712352b500e17974b245a6dce9e11a73213", workflow)
        self.assertIn("game-ci/unity-builder@eb1b9fba120c6e62c9fb7a7a81d6c107ce004c45", workflow)
        self.assertIn("cliVersion: v0.1.77", workflow)
        self.assertEqual(workflow.count("unityVersion: auto"), 2)
        self.assertIn("androidTargetSdkVersion: 36", workflow)
        self.assertEqual(workflow.count("containerRegistryImageVersion: '4'"), 2)
        self.assertIn("UNITY_EMAIL", workflow)
        self.assertIn("UNITY_PASSWORD", workflow)
        self.assertIn("UNITY_LICENSE is not required", workflow)
        self.assertNotIn("UNITY_LICENSE:", workflow)
        self.assertNotIn("6000.0.", workflow)
        self.assertNotIn("pull_request:", workflow)

    def test_prerelease_workflow_is_main_only_manual_and_verifies_signed_apk(self):
        workflow = (ROOT / ".github/workflows/android-prerelease.yml").read_text()
        self.assertIn("workflow_dispatch:", workflow)
        self.assertIn("github.ref == 'refs/heads/main'", workflow)
        self.assertNotIn("pull_request:", workflow)
        self.assertIn("contents: write", workflow)
        self.assertIn("v0.1.0-preview.1", workflow)
        self.assertIn("git ls-remote --exit-code", workflow)
        self.assertIn("apksigner", workflow)
        self.assertIn("targetSdkVersion:'36'", workflow)
        self.assertIn("sdkVersion:'26'", workflow)
        self.assertIn("gh release create", workflow)
        self.assertIn("--prerelease", workflow)
        self.assertIn("LanternsOfSaltwind-debug.apk", workflow)
        self.assertIn("UNITY_EMAIL", workflow)
        self.assertIn("UNITY_PASSWORD", workflow)
        self.assertNotIn("UNITY_LICENSE:", workflow)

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
