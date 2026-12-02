#!/usr/bin/env bash
# Rebuilds the ZoneRush dev database from scratch inside the Docker container:
#   given MS3_Database_Solution.sql  ->  seed_data.sql  ->  Team_58.sql
# Usage: bash dev/setup-db.sh
set -euo pipefail
cd "$(dirname "$0")/.."
source dev/.env
C=zonerush-sql
SQL="/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $MSSQL_SA_PASSWORD -C -b -I"

echo "Waiting for SQL Server..."
for i in $(seq 1 60); do
  if docker exec $C $SQL -Q "SELECT 1" >/dev/null 2>&1; then break; fi
  sleep 2
done

echo "Dropping old database (if any)..."
docker exec $C $SQL -Q "IF DB_ID('LocalDeliveryMarketplace_Team_00') IS NOT NULL BEGIN ALTER DATABASE LocalDeliveryMarketplace_Team_00 SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE LocalDeliveryMarketplace_Team_00; END"

echo "1/3 Given database script..."
docker exec $C $SQL -i /sql/MS3_Database_Solution.sql >/dev/null

echo "2/3 Seed data..."
docker exec $C sh -c "sed 's/LocalDeliveryMarketplace_Team_XX/LocalDeliveryMarketplace_Team_00/' /sql/seed_data.sql > /tmp/seed.sql"
docker exec $C $SQL -i /tmp/seed.sql

echo "3/3 Team_58.sql helpers..."
docker cp Team_58.sql $C:/tmp/Team_58.sql >/dev/null
docker exec $C $SQL -i /tmp/Team_58.sql

echo "Done."
