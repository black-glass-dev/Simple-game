#!/usr/bin/env bash
# Convert credential values to --option=value so a leading @ is not treated as a response-file path.
set -Eeuo pipefail

client="${UNITY_LICENSING_CLIENT_REAL_PATH:-/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client}"
args=()
while (($#)); do
  case "$1" in
    --username|--password)
      option="$1"
      shift
      if (($#)); then
        args+=("${option}=$1")
        shift
      else
        args+=("$option")
      fi
      ;;
    *)
      args+=("$1")
      shift
      ;;
  esac
done

# Deliberately do not log arguments: this contains Unity account credentials.
exec "$client" "${args[@]}"
