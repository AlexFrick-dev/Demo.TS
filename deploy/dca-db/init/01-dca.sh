#!/bin/bash
# Роль, база и схема модуля DCA.
# Таблицы создаёт DataInit модуля (FluentMigrator) без указания схемы:
# search_path по умолчанию "$user", public → таблицы попадают в схему dca.
# Схема нужна до первого запуска DataInit: иначе служебные таблицы миграций
# окажутся в public, и генератор миграций не увидит модель базы.
# Пароль берётся из DCA_PASSWORD (dca-db/run.ps1).
set -e

psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
     -v dca_password="$DCA_PASSWORD" <<'EOSQL'
CREATE ROLE dca LOGIN NOSUPERUSER INHERIT NOCREATEDB NOCREATEROLE
    PASSWORD :'dca_password';
CREATE DATABASE dca;
REVOKE ALL ON DATABASE dca FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE dca TO dca;
EOSQL

psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d dca <<'EOSQL'
CREATE SCHEMA dca AUTHORIZATION dca;
EOSQL
