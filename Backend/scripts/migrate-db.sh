#!/usr/bin/env bash
set -euo pipefail

# Applies EF Core migrations for CloudOps Intelligence Hub as a separate
# deployment step (never during Functions host startup).
#
# Usage:
#   ./scripts/migrate-db.sh                  # Apply pending migrations to SQL Server
#   ./scripts/migrate-db.sh --script [path]  # Generate idempotent SQL script (default: migrations.sql)
#   ./scripts/migrate-db.sh --list           # List migrations

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
INFRA_PROJECT="${REPO_ROOT}/src/CloudOps.Infrastructure/CloudOps.Infrastructure.csproj"
CONTEXT="CloudOpsDbContext"

MODE="update"
SCRIPT_OUTPUT="${REPO_ROOT}/migrations.sql"
CONFIGURATION="${CONFIGURATION:-Debug}"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --script)
      MODE="script"
      if [[ $# -gt 1 && "$2" != --* ]]; then
        SCRIPT_OUTPUT="$2"
        shift
      fi
      shift
      ;;
    --list)
      MODE="list"
      shift
      ;;
    --configuration|-c)
      CONFIGURATION="$2"
      shift 2
      ;;
    -h|--help)
      sed -n '3,11p' "$0"
      exit 0
      ;;
    *)
      echo "Unknown option: $1" >&2
      exit 1
      ;;
  esac
done

if ! command -v dotnet >/dev/null 2>&1; then
  echo "Error: dotnet SDK is required." >&2
  exit 1
fi

if ! dotnet ef --version >/dev/null 2>&1; then
  echo "Error: dotnet-ef tool is not installed. Install with: dotnet tool install --global dotnet-ef --version 10.0.*" >&2
  exit 1
fi

case "$MODE" in
  update)
    if [[ -z "${ConnectionStrings__CloudOpsDb:-}" ]]; then
      echo "Error: ConnectionStrings__CloudOpsDb must be set before applying migrations." >&2
      exit 1
    fi
    echo "Applying EF Core migrations for ${CONTEXT}..."
    dotnet ef database update \
      --project "${INFRA_PROJECT}" \
      --startup-project "${INFRA_PROJECT}" \
      --context "${CONTEXT}" \
      --configuration "${CONFIGURATION}" \
      --no-build
    echo "Migrations applied successfully."
    ;;
  script)
    # Design-time script generation inspects the EF Core model and does not connect to SQL Server.
    export ConnectionStrings__CloudOpsDb="${ConnectionStrings__CloudOpsDb:-Server=localhost;Database=CloudOps_DesignTime;Trusted_Connection=True;TrustServerCertificate=True}"
    mkdir -p "$(dirname "${SCRIPT_OUTPUT}")"
    echo "Generating idempotent SQL migration script at ${SCRIPT_OUTPUT}..."
    dotnet ef migrations script \
      --project "${INFRA_PROJECT}" \
      --startup-project "${INFRA_PROJECT}" \
      --context "${CONTEXT}" \
      --configuration "${CONFIGURATION}" \
      --idempotent \
      --output "${SCRIPT_OUTPUT}" \
      --no-build
    echo "Idempotent SQL script written to ${SCRIPT_OUTPUT}."
    ;;
  list)
    export ConnectionStrings__CloudOpsDb="${ConnectionStrings__CloudOpsDb:-Server=localhost;Database=CloudOps_DesignTime;Trusted_Connection=True;TrustServerCertificate=True}"
    dotnet ef migrations list \
      --project "${INFRA_PROJECT}" \
      --startup-project "${INFRA_PROJECT}" \
      --context "${CONTEXT}" \
      --configuration "${CONFIGURATION}" \
      --no-build
    ;;
esac
