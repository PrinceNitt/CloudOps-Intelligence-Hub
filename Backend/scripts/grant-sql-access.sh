#!/usr/bin/env bash
# Grants the Function App's user-assigned managed identity read/write access to
# Azure SQL. Idempotent. The caller must be signed in to Azure (az login or
# azure/login in CI) as a member of the SQL Entra admin principal.
#
# Usage: scripts/grant-sql-access.sh <sql-server-fqdn> <database> <identity-name>
set -euo pipefail

if [[ $# -ne 3 ]]; then
  echo "Usage: $0 <sql-server-fqdn> <database> <identity-name>" >&2
  exit 1
fi

SQL_SERVER_FQDN="$1"
SQL_DATABASE="$2"
IDENTITY_NAME="$3"

if [[ ! "$IDENTITY_NAME" =~ ^[A-Za-z0-9._-]+$ ]]; then
  echo "Error: identity name contains unsupported characters." >&2
  exit 1
fi

SQLCMD_BIN="${SQLCMD_BIN:-sqlcmd}"
if ! command -v "${SQLCMD_BIN}" >/dev/null 2>&1; then
  echo "Error: go-sqlcmd is required (set SQLCMD_BIN to its path). Install from https://aka.ms/go-sqlcmd." >&2
  exit 1
fi

if [[ ! "$SQL_SERVER_FQDN" =~ ^[A-Za-z0-9.-]+$ || ! "$SQL_DATABASE" =~ ^[A-Za-z0-9_-]+$ ]]; then
  echo "Error: server or database name contains unsupported characters." >&2
  exit 1
fi

read -r -d '' SQL_QUERIES <<SQL || true
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'${IDENTITY_NAME}')
  CREATE USER [${IDENTITY_NAME}] FROM EXTERNAL PROVIDER;
IF IS_ROLEMEMBER('db_datareader', N'${IDENTITY_NAME}') = 0
  ALTER ROLE db_datareader ADD MEMBER [${IDENTITY_NAME}];
IF IS_ROLEMEMBER('db_datawriter', N'${IDENTITY_NAME}') = 0
  ALTER ROLE db_datawriter ADD MEMBER [${IDENTITY_NAME}];
SQL

echo "Granting db_datareader/db_datawriter on ${SQL_DATABASE} to ${IDENTITY_NAME}"
"${SQLCMD_BIN}" \
  -S "${SQL_SERVER_FQDN}" \
  -d "${SQL_DATABASE}" \
  --authentication-method ActiveDirectoryDefault \
  -b \
  -Q "${SQL_QUERIES}"
echo "SQL access granted."
