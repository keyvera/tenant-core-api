-- Initialize databases for Ory Stack
-- This script creates separate databases for each service to avoid table name collisions
-- This script runs automatically when PostgreSQL container is first initialized

-- Create databases (PostgreSQL init scripts run as postgres superuser)
SELECT 'CREATE DATABASE keto_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'keto_db')\gexec

SELECT 'CREATE DATABASE hydra_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'hydra_db')\gexec

SELECT 'CREATE DATABASE kratos_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'kratos_db')\gexec

SELECT 'CREATE DATABASE iam_dev'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'iam_dev')\gexec

-- Grant privileges to iam_user (created by POSTGRES_USER environment variable)
GRANT ALL PRIVILEGES ON DATABASE keto_db TO iam_user;
GRANT ALL PRIVILEGES ON DATABASE hydra_db TO iam_user;
GRANT ALL PRIVILEGES ON DATABASE kratos_db TO iam_user;
GRANT ALL PRIVILEGES ON DATABASE iam_dev TO iam_user;
