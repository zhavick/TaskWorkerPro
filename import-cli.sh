#!/usr/bin/env bash
# TrackerKerja Modern — CLI Import Data (Server Induk / File Lokal .ZIP & .SQL)
#
# Mode 1 — Import dari Server Induk (Remote Host):
#   ./import-cli.sh --host https://tracker.domain.com \
#       --token <TOKEN> \
#       --admin-password <PASSWORD_ADMIN> \
#       --ssl true \
#       --clean false \
#       [--docker trackerkerja_backend]
#
#   Atau interaktif:
#   ./import-cli.sh --remote [--docker trackerkerja_backend]
#
# Mode 2 — Import dari File Lokal (.ZIP / .SQL):
#   ./import-cli.sh /path/to/backup.zip [--clean true|false] [--docker trackerkerja_backend]

set -euo pipefail

FILE=""
REMOTE_MODE="false"
HOST_URL=""
TOKEN=""
ADMIN_PASSWORD=""
ADMIN_EMAIL=""
SSL_VAL=""
CLEAN_VAL=""
INCLUDE_FILES="true"
TRIGGERED_BY="cli-import"
DOCKER_CONTAINER=""

print_help() {
  cat <<EOF
================================================================
 TrackerKerja Modern — CLI Import Data (Server Induk & File Lokal)
================================================================
Mode 1 — Import dari Server Induk:
  $0 --host <url-induk> --token <token> --admin-password <sandi-admin> --ssl <true|false> --clean <true|false> [--docker <container>]
  $0 --remote [--docker <container>]

Mode 2 — Import dari File Lokal (.zip / .sql):
  $0 <path-file.zip|sql> [--clean [true|false]] [--docker <container>]

Opsi:
  --token, -t <token>            1. Token sinkronisasi / JWT
  --admin-password, -p <sandi>   2. Password Administrator
  --admin-email <email>          (Opsional) Email spesifik Administrator
  --host, -H <url>               3. Host Server Induk
  --ssl <true|false>             4. SSL Enable (true/false, default: true)
  --clean [true|false]           5. Pengosongan data sebelum import (true/false, default: false)
  --remote, --from-host          Jalankan mode interaktif import dari server induk
  --docker <container_name>      Eksekusi di dalam container Docker backend
  -h, --help                     Tampilkan bantuan ini
================================================================
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --remote|--from-host|--import-host|import-host)
      REMOTE_MODE="true"
      shift
      ;;
    --host|--host-url|-H)
      REMOTE_MODE="true"
      HOST_URL="${2:-}"
      shift 2
      ;;
    --token|--api-key|-t)
      TOKEN="${2:-}"
      shift 2
      ;;
    --admin-password|--password|-p)
      ADMIN_PASSWORD="${2:-}"
      shift 2
      ;;
    --admin-email|--email)
      ADMIN_EMAIL="${2:-}"
      shift 2
      ;;
    --ssl|--ssl-enable)
      SSL_VAL="${2:-}"
      shift 2
      ;;
    --no-ssl)
      SSL_VAL="false"
      shift
      ;;
    --clean|--clear|--pengosongan-data)
      if [[ $# -ge 2 && "${2:-}" != -* ]]; then
        CLEAN_VAL="$2"
        shift 2
      else
        CLEAN_VAL="true"
        shift
      fi
      ;;
    --include-files)
      INCLUDE_FILES="${2:-true}"
      shift 2
      ;;
    --triggered-by)
      TRIGGERED_BY="${2:-cli-import}"
      shift 2
      ;;
    --docker)
      DOCKER_CONTAINER="${2:-}"
      shift 2
      ;;
    -h|--help)
      print_help
      exit 0
      ;;
    *)
      if [[ -z "$FILE" && "$1" != -* ]]; then
        FILE="$1"
      fi
      shift
      ;;
  esac
done

normalize_bool() {
  local raw="${1:-}"
  local def="${2:-false}"
  local label="${3:-boolean}"
  if [[ -z "$raw" ]]; then
    echo "$def"
    return 0
  fi
  local lower
  lower="$(echo "$raw" | tr '[:upper:]' '[:lower:]')"
  case "$lower" in
    true|1|yes|y|ya|on) echo "true" ;;
    false|0|no|n|tidak|off) echo "false" ;;
    *)
      echo "[ERROR] Nilai $label tidak valid ('$raw'). Gunakan 'true' atau 'false'." >&2
      exit 1
      ;;
  esac
}

if [[ "$REMOTE_MODE" == "false" && -z "$FILE" && -n "$TOKEN" ]]; then
  REMOTE_MODE="true"
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PUBLISHED_DLL="${SCRIPT_DIR}/backend/src/TrackerKerja.WebApi/bin/Release/net8.0/publish/TrackerKerja.WebApi.dll"
CSPROJ="${SCRIPT_DIR}/backend/src/TrackerKerja.WebApi/TrackerKerja.WebApi.csproj"

run_dotnet_cli() {
  if [[ -n "$DOCKER_CONTAINER" ]]; then
    echo "[Docker] Menjalankan CLI import di dalam container '${DOCKER_CONTAINER}'..."
    docker exec -i "$DOCKER_CONTAINER" dotnet TrackerKerja.WebApi.dll "$@"
    return $?
  elif [[ -f "$PUBLISHED_DLL" ]]; then
    dotnet "$PUBLISHED_DLL" "$@"
  elif [[ -f "TrackerKerja.WebApi.dll" ]]; then
    dotnet TrackerKerja.WebApi.dll "$@"
  else
    dotnet run --project "$CSPROJ" -- "$@"
  fi
}

if [[ "$REMOTE_MODE" == "true" ]]; then
  if [[ -z "$TOKEN" ]]; then
    read -r -p "1. Token Sinkronisasi / JWT: " TOKEN
  fi
  if [[ -z "$ADMIN_PASSWORD" ]]; then
    read -r -s -p "2. Password Admin: " ADMIN_PASSWORD
    echo ""
  fi
  if [[ -z "$HOST_URL" ]]; then
    read -r -p "3. Host Server Induk (contoh: https://tracker.saidilmuna.space): " HOST_URL
  fi
  if [[ -z "$SSL_VAL" ]]; then
    read -r -p "4. SSL Enable (true/false) [true]: " SSL_VAL
  fi
  if [[ -z "$CLEAN_VAL" ]]; then
    read -r -p "5. Pengosongan Data (true/false) [false]: " CLEAN_VAL
  fi

  SSL_NORM="$(normalize_bool "$SSL_VAL" "true" "SSL Enable (--ssl)")"
  CLEAN_NORM="$(normalize_bool "$CLEAN_VAL" "false" "Pengosongan Data (--clean)")"
  INC_NORM="$(normalize_bool "$INCLUDE_FILES" "true" "--include-files")"

  CLI_ARGS=(
    import
    --host "$HOST_URL"
    --token "$TOKEN"
    --admin-password "$ADMIN_PASSWORD"
    --ssl "$SSL_NORM"
    --clean "$CLEAN_NORM"
    --include-files "$INC_NORM"
    --non-interactive
  )

  if [[ -n "$ADMIN_EMAIL" ]]; then
    CLI_ARGS+=(--admin-email "$ADMIN_EMAIL")
  fi
  if [[ -n "$TRIGGERED_BY" && "$TRIGGERED_BY" != "cli-import" ]]; then
    CLI_ARGS+=(--triggered-by "$TRIGGERED_BY")
  fi

  run_dotnet_cli "${CLI_ARGS[@]}"
  exit $?
fi

# Mode File Lokal (.zip / .sql)
if [[ -z "$FILE" || ! -f "$FILE" ]]; then
  echo "[ERROR] File tidak ditemukan: ${FILE:-<kosong>}. Gunakan --remote untuk import dari server induk atau --help." >&2
  exit 1
fi

EXT="${FILE##*.}"
EXT_LOWER="$(echo "$EXT" | tr '[:upper:]' '[:lower:]')"
if [[ "$EXT_LOWER" != "zip" && "$EXT_LOWER" != "sql" ]]; then
  echo "[ERROR] Format file tidak didukung (.$EXT_LOWER). Gunakan .zip atau .sql." >&2
  exit 1
fi

CLEAN_NORM="$(normalize_bool "$CLEAN_VAL" "false" "Pengosongan Data (--clean)")"
EXTRA_ARGS=(--clean "$CLEAN_NORM" --triggered-by "$TRIGGERED_BY")
if [[ -n "$ADMIN_PASSWORD" ]]; then
  EXTRA_ARGS+=(--admin-password "$ADMIN_PASSWORD")
fi
if [[ -n "$ADMIN_EMAIL" ]]; then
  EXTRA_ARGS+=(--admin-email "$ADMIN_EMAIL")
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

run_dotnet_cli import "$FILE" "${EXTRA_ARGS[@]}"
