#!/usr/bin/env bash
# Verify the produced APK and retain concise tool diagnostics for redaction/summary.
set -Eeuo pipefail

: "${APK_PATH:?APK_PATH must name the APK relative to the workspace}"
readonly verify_log="artifacts/unity-build/apk-verification.log"
readonly release_apk="release-assets/LanternsOfSaltwind-debug.apk"
readonly checksum_file="${release_apk}.sha256"
mkdir -p "$(dirname "$verify_log")"
: > "$verify_log"

on_exit() {
  local status=$?
  if (( status != 0 )); then
    printf '[ERROR] verify-android-apk.sh exited with status %s (source line %s).\n' "$status" "${BASH_LINENO[0]:-unknown}" >> "$verify_log" || true
  fi
}
trap on_exit EXIT

if [[ ! -s "$APK_PATH" ]]; then
  printf '[ERROR] APK is missing or empty at %s\n' "$APK_PATH" >> "$verify_log"
  printf 'APK verification failed: expected non-empty %s; see redacted job summary.\n' "$APK_PATH"
  exit 1
fi

set +e
docker run --rm \
  --volume "$GITHUB_WORKSPACE:/workspace:ro" \
  --env APK_PATH="$APK_PATH" \
  --entrypoint bash \
  unityci/editor:ubuntu-6000.3.30f1-android-4 \
  -s > "$verify_log" 2>&1 <<'VERIFY_APK'
set -euo pipefail
apk="/workspace/${APK_PATH}"
sdk_tools="$(find /opt/unity -type f -name apksigner -print -quit)"
aapt="$(find /opt/unity -type f -name aapt -print -quit)"
if [[ -z "$sdk_tools" || ! -x "$sdk_tools" ]]; then
  echo "[ERROR] Android SDK apksigner executable not found under /opt/unity."
  exit 1
fi
if [[ -z "$aapt" || ! -x "$aapt" ]]; then
  echo "[ERROR] Android SDK aapt executable not found under /opt/unity."
  exit 1
fi
if [[ ! -s "$apk" ]]; then
  echo "[ERROR] APK is missing or empty inside verification container: $apk"
  exit 1
fi

if ! signature_output="$("$sdk_tools" verify --verbose --print-certs "$apk" 2>&1)"; then
  echo "[ERROR] apksigner verify failed for the generated APK:"
  printf '%s\n' "$signature_output"
  exit 1
fi
printf '%s\n' "$signature_output"

if ! badging="$("$aapt" dump badging "$apk" 2>&1)"; then
  echo "[ERROR] aapt could not read the generated APK manifest:"
  printf '%s\n' "$badging"
  exit 1
fi

if ! grep -Fq "sdkVersion:'26'" <<< "$badging"; then
  actual="$(grep -E "^sdkVersion:" <<< "$badging" || true)"
  echo "[ERROR] Expected minSdk 26; observed: ${actual:-no sdkVersion entry}"
  exit 1
fi
if ! grep -Fq "targetSdkVersion:'36'" <<< "$badging"; then
  actual="$(grep -E "^targetSdkVersion:" <<< "$badging" || true)"
  echo "[ERROR] Expected targetSdk 36; observed: ${actual:-no targetSdkVersion entry}"
  exit 1
fi
if ! grep -Fq "package: name='com.blackglass.saltwind'" <<< "$badging"; then
  actual="$(grep -E "^package:" <<< "$badging" || true)"
  echo "[ERROR] Expected package com.blackglass.saltwind; observed: ${actual:-no package entry}"
  exit 1
fi
printf '%s\n' "$badging"
VERIFY_APK
status=$?
set -e
python3 - "$verify_log" <<'CAPTURE_LIMIT'
from pathlib import Path
import sys

path = Path(sys.argv[1])
maximum = 1024 * 1024
size = path.stat().st_size
if size > maximum:
    half = maximum // 2
    omitted = size - (half * 2)
    with path.open("rb") as stream:
        head = stream.read(half)
        stream.seek(-half, 2)
        tail = stream.read(half)
    path.write_bytes(
        head
        + f"\n[APK verification log clipped; {omitted} middle bytes omitted.]\n".encode()
        + tail
    )
CAPTURE_LIMIT

if (( status != 0 )); then
  printf '\n[ERROR] APK signature/package/API verification container exited with code %s.\n' "$status" >> "$verify_log"
  printf 'APK signature/package/API verification failed (exit %s); see the redacted job summary.\n' "$status"
  exit "$status"
fi

printf '\nAPK signature, package, minSdk 26, and targetSdk 36 checks passed.\n' >> "$verify_log"
if ! checksum_line="$(sha256sum "$APK_PATH" 2>&1)"; then
  printf '[ERROR] sha256sum failed for %s: %s\n' "$APK_PATH" "$checksum_line" >> "$verify_log"
  printf 'APK checksum generation failed; see the redacted job summary.\n'
  exit 1
fi
checksum="${checksum_line%% *}"
if ! mkdir -p "$(dirname "$release_apk")"; then
  printf '[ERROR] Could not create release-assets/ for the verified APK.\n' >> "$verify_log"
  printf 'Verified APK staging failed; see the redacted job summary.\n'
  exit 1
fi
if ! copy_output="$(cp "$APK_PATH" "$release_apk" 2>&1)"; then
  printf '[ERROR] Could not stage the verified APK as %s: %s\n' "$release_apk" "$copy_output" >> "$verify_log"
  printf 'Verified APK staging failed; see the redacted job summary.\n'
  exit 1
fi
if ! printf '%s  %s\n' "$checksum" "$(basename "$release_apk")" > "$checksum_file"; then
  printf '[ERROR] Could not write checksum file %s.\n' "$checksum_file" >> "$verify_log"
  printf 'APK checksum file could not be written; see the redacted job summary.\n'
  exit 1
fi
printf '[host] sha256sum completed: %s\n' "$checksum_line" >> "$verify_log"
printf 'APK signature, package, API checks, and checksum staging passed.\n' >> "$verify_log"
printf 'APK signature, package, and API checks passed.\n'
