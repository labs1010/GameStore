#!/usr/bin/env bash
set -euo pipefail
cd /project
[[ "$OrdersPassword" =~ ^[a-zA-Z0-9]{16,128}$ ]] || { echo "Invalid OrdersPassword format"; exit 2; }
for file in db/p1/schema.sql db/p1/procedures.sql db/p1/seed.sql scripts/orders-access.sql; do
    /opt/mssql-tools18/bin/sqlcmd -S "$SQL_TARGET" -U sa -C -b -i "$file"
done
echo "Orders schema, procedures, seed and grants applied."
