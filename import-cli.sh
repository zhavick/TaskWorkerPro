#!/usr/bin/env bash
# TrackerKerja Modern — CLI Import Data (.ZIP / .SQL) dari Terminal Server
# Penggunaan:
#   ./import-cli.sh /path/to/backup.zip [--clean] [--triggered-by userId] [--docker container_name]

set -euo pipefail

FILE=""
CLEAN_FLAG=""
TRIGGERED_BY="cli-import"
DOCKER_CONTAINER=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --clean|--clear)
      CLEAN_FLAG="--clean"
      shift
      ;;
    --triggered-by)
      TRIGGERED_BY="$2"
      shift 2
      ;;
    --docker)
      DOCKER_CONTAINER="$2"
      shift 2
      ;;
    -h|--help)
      echo "Penggunaan: $0 <path-file.zip|sql> [--clean] [--triggered-by <userId>] [--docker <container_name>]"
      exit 0
      ;;
    *)
      if [[ -z "$FILE" ]]; then
        FILE="$1"
      fi
      shift
      ;;
  esac
done

if [[ -z "$FILE" || ! -f "$FILE" ]]; then
  echo "[ERROR] File tidak ditemukan: ${FILE:-<kosong>}" >&2
  exit 1
fi

EXT="${FILE##*.}"
EXT_LOWER="$(echo "$EXT" | tr '[:upper:]' '[:lower:]')"
if [[ "$EXT_LOWER" != "zip" && "$EXT_LOWER" != "sql" ]]; then
  echo "[ERROR] Format file tidak didukung (.$EXT_LOWER). Gunakan .zip atau .sql." >&2
  exit 1
fi

EXTRA_ARGS=(--triggered-by "$TRIGGERED_BY")
if [[ -n "$CLEAN_FLAG" ]]; then
  EXTRA_ARGS+=("$CLEAN_FLAG")
fi

if [[ -n "$DOCKER_CONTAINER" ]]; then
  BASENAME="$(basename "$FILE")"
  REMOTE_PATH="/tmp/cli_import_${BASENAME}"
  echo "[Docker] Menyalin '$FILE' ke container '${DOCKER_CONTAINER}:${REMOTE_PATH}'..."
  docker cp "$FILE" "${DOCKER_CONTAINER}:${REMOTE_PATH}"
  trap 'docker exec "$DOCKER_CONTAINER" rm -f "$REMOTE_PATH" >/dev/null 2>&1 || true' EXIT
  echo "[Docker] Menjalankan CLI import di dalam container '${DOCKER_CONTAINER}'..."
  docker exec -i "$DOCKER_CONTAINER" dotnet TrackerKerja.WebApi.dll import "$REMOTE_PATH" "${EXTRA_ARGS[@]}"
  exit $?
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PUBLISHED_DLL="${SCRIPT_DIR}/backend/src/TrackerKerja.WebApi/bin/Release/net8.0/publish/TrackerKerja.WebApi.dll"
CSPROJ="${SCRIPT_DIR}/backend/src/TrackerKerja.WebApi/TrackerKerja.WebApi.csproj"

if [[ -f "$PUBLISHED_DLL" ]]; then
  dotnet "$PUBLISHED_DLL" import "$FILE" "${EXTRA_ARGS[@]}"
elif [[ -f "TrackerKerja.WebApi.dll" ]]; then
  dotnet TrackerKerja.WebApi.dll import "$FILE" "${EXTRA_ARGS[@]}"
else
  dotnet run --project "$CSPROJ" -- import "$FILE" "${EXTRA_ARGS[@]}"
fi
