#!/bin/bash
set -e

# This script ensures databases exist on every container startup
# It runs after PostgreSQL is healthy

echo "Ensuring databases exist..."

# Wait for PostgreSQL to be ready
until PGPASSWORD="${POSTGRES_PASSWORD}" psql -h "${PGHOST:-postgres}" -U "${POSTGRES_USER}" -d postgres -c '\q' 2>/dev/null; do
  >&2 echo "PostgreSQL is unavailable - sleeping"
  sleep 1
done

echo "PostgreSQL is ready. Creating databases if they don't exist..."

# Create databases if they don't exist using psql with proper escaping
PGPASSWORD="${POSTGRES_PASSWORD}" psql -h "${PGHOST:-postgres}" -U "${POSTGRES_USER}" -d postgres <<-EOSQL
  DO \$\$
  BEGIN
    IF NOT EXISTS (SELECT FROM pg_database WHERE datname = 'keto_db') THEN
      CREATE DATABASE keto_db;
    END IF;
    
    IF NOT EXISTS (SELECT FROM pg_database WHERE datname = 'hydra_db') THEN
      CREATE DATABASE hydra_db;
    END IF;
    
    IF NOT EXISTS (SELECT FROM pg_database WHERE datname = 'kratos_db') THEN
      CREATE DATABASE kratos_db;
    END IF;
    
    IF NOT EXISTS (SELECT FROM pg_database WHERE datname = 'iam_dev') THEN
      CREATE DATABASE iam_dev;
    END IF;
  END
  \$\$;
  
  GRANT ALL PRIVILEGES ON DATABASE keto_db TO ${POSTGRES_USER};
  GRANT ALL PRIVILEGES ON DATABASE hydra_db TO ${POSTGRES_USER};
  GRANT ALL PRIVILEGES ON DATABASE kratos_db TO ${POSTGRES_USER};
  GRANT ALL PRIVILEGES ON DATABASE iam_dev TO ${POSTGRES_USER};
EOSQL

echo "Databases initialized successfully!"
