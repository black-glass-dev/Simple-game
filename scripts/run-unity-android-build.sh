#!/usr/bin/env bash
# Run the pinned GameCI CLI build while retaining redacted stdout/stderr diagnostics.
set -Eeuo pipefail

readonly cli_version="v0.1.77"
readonly project_root="${GITHUB_WORKSPACE:-$(pwd)}"
readonly diagnostics_dir="${project_root}/artifacts/unity-build"
readonly raw_log="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/unity-android-build-raw.log"
readonly archive="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/game-ci-linux-x64-${cli_version}.tar.gz"
readonly extract_dir="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/game-ci-cli-build-${cli_version}"

mkdir -p "$diagnostics_dir" "$extract_dir"
: > "$raw_log"

redact_log() {
  local status=$?
  if command -v sudo >/dev/null 2>&1 && sudo -n true 2>/dev/null; then
    sudo -n chown -R "$(id -u):$(id -g)" "$diagnostics_dir"
  fi
  python3 scripts/redact-unity-artifacts.py "$diagnostics_dir" "$raw_log" "$diagnostics_dir/gameci-build.log"
  rm -f "$raw_log" "$archive"
  return "$status"
}
trap redact_log EXIT

log() {
  printf '%s\n' "$*" | tee -a "$raw_log"
}

if [[ ! -f ProjectSettings/ProjectVersion.txt ]]; then
  log "ProjectSettings/ProjectVersion.txt is missing; cannot resolve the pinned Unity editor version."
  exit 1
fi
unity_version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | head -n 1)"
if [[ ! "$unity_version" =~ ^[0-9]+\.[0-9]+\.[0-9]+[a-z][0-9]+$ ]]; then
  log "ProjectSettings/ProjectVersion.txt does not contain a valid pinned editor version."
  exit 1
fi

if ! command -v curl >/dev/null 2>&1 || ! command -v tar >/dev/null 2>&1; then
  log "Required download tools curl and tar are missing on the runner."
  exit 1
fi

asset_url="https://github.com/game-ci/cli/releases/download/${cli_version}/game-ci-linux-x64.tar.gz"
log "Downloading pinned GameCI CLI ${cli_version}."
set +e
curl --fail --location --silent --show-error "$asset_url" --output "$archive" 2>&1 | tee -a "$raw_log" >/dev/null
status=${PIPESTATUS[0]}
set -e
if (( status != 0 )); then
  log "GameCI CLI download failed with exit code ${status}."
  exit "$status"
fi

set +e
tar -xzf "$archive" -C "$extract_dir" 2>&1 | tee -a "$raw_log" >/dev/null
status=${PIPESTATUS[0]}
set -e
if (( status != 0 )); then
  log "GameCI CLI extraction failed with exit code ${status}."
  exit "$status"
fi

cli="${extract_dir}/game-ci"
if [[ ! -x "$cli" ]]; then
  log "Pinned GameCI CLI binary was not found after extraction."
  exit 1
fi

log "Starting Android APK build with Unity ${unity_version} and Android target API 36."
set +e
"$cli" build . \
  --targetPlatform=Android \
  "--engineVersion=${unity_version}" \
  --buildMethod=LanternsOfSaltwind.Editor.AndroidBuild.BuildDebug \
  --buildName=LanternsOfSaltwind-debug \
  --buildsPath=build \
  --androidExportType=androidPackage \
  --androidTargetSdkVersion=36 \
  --collectUnityLogs \
  --unityLogsOutputDir=artifacts/unity-build/unity-internal \
  --streamUnityLogs \
  --streamUnityLogPaths="${project_root}/artifacts/unity-build/unity-editor.log" \
  --dockerEnv=UNITY_LICENSING_CLIENT_PATH=/github/workspace/scripts/unity-licensing-client-wrapper.sh \
  --customParameters="-logFile /github/workspace/artifacts/unity-build/unity-editor.log" \
  --containerRegistryImageVersion=4 2>&1 | tee -a "$raw_log" >/dev/null
status=${PIPESTATUS[0]}
set -e
log "GameCI Android build command exited with code ${status}."
exit "$status"
