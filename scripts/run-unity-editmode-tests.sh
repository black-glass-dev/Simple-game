#!/usr/bin/env bash
# Run the pinned GameCI test CLI and keep its output for a redacted always-run artifact upload.
set -Eeuo pipefail

readonly cli_version="v0.1.77"
readonly project_root="${GITHUB_WORKSPACE:-$(pwd)}"
readonly artifacts_dir="${project_root}/artifacts/unity-tests"
readonly raw_log="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/unity-editmode-raw.log"
readonly artifact_log="${artifacts_dir}/unity-editmode.log"
readonly archive="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/game-ci-linux-x64-${cli_version}.tar.gz"
readonly extract_dir="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/game-ci-cli-${cli_version}"

mkdir -p "$artifacts_dir" "$extract_dir"
: > "$raw_log"

redact_log() {
  local status=$?
  if command -v sudo >/dev/null 2>&1 && sudo -n true 2>/dev/null; then
    sudo -n chown -R "$(id -u):$(id -g)" "$artifacts_dir"
  fi
  python3 scripts/redact-unity-artifacts.py "$artifacts_dir" "$raw_log" "$artifact_log"
  rm -f "$raw_log" "$archive"
  return "$status"
}
trap redact_log EXIT

log() {
  printf '%s\n' "$*" | tee -a "$raw_log"
}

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

log "Starting Unity EditMode tests with the project-pinned Editor and GameCI image series 4."
set +e
"$cli" test --docker --dockerShmSize=1025m --engine=unity . \
  --testPlatforms=editmode \
  --artifactsPath=artifacts/unity-tests \
  --dockerEnv=UNITY_LICENSING_CLIENT_PATH=/github/workspace/scripts/unity-licensing-client-wrapper.sh \
  --containerRegistryImageVersion=4 2>&1 | tee -a "$raw_log" >/dev/null
status=${PIPESTATUS[0]}
set -e
log "GameCI test command exited with code ${status}."
exit "$status"
