#!/bin/bash
# Роли, база и схема модуля TS.
#   ts           — владелец схемы, модуль TS и DataInit;
#   ts_collector — Telegraf: INSERT в ts.signalvalue;
#   ts_viewer    — Grafana: SELECT на справочники сигналов и ряды.
# Таблицы и права на них создаёт DataInit модуля без указания схемы:
# search_path по умолчанию "$user", public → таблицы попадают в схему ts.
# Схема нужна до первого запуска DataInit: иначе служебные таблицы миграций
# окажутся в public, и генератор миграций не увидит модель базы.
# Расширение timescaledb ставит суперпользователь — гипертаблицу создаёт миграция.
# Пароли — TS_PASSWORD, TS_COLLECTOR_PASSWORD, TS_VIEWER_PASSWORD (ts-db/run.ps1).
set -e

psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
     -v ts_password="$TS_PASSWORD" \
     -v collector_password="$TS_COLLECTOR_PASSWORD" \
     -v viewer_password="$TS_VIEWER_PASSWORD" <<'EOSQL'
CREATE ROLE ts LOGIN NOSUPERUSER INHERIT NOCREATEDB NOCREATEROLE
    PASSWORD :'ts_password';
CREATE ROLE ts_collector LOGIN NOSUPERUSER NOINHERIT NOCREATEDB NOCREATEROLE
    PASSWORD :'collector_password';
CREATE ROLE ts_viewer LOGIN NOSUPERUSER NOINHERIT NOCREATEDB NOCREATEROLE
    PASSWORD :'viewer_password';
CREATE DATABASE ts;
REVOKE ALL ON DATABASE ts FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE ts TO ts;
GRANT CONNECT ON DATABASE ts TO ts_collector, ts_viewer;
EOSQL

psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d ts <<'EOSQL'
CREATE EXTENSION IF NOT EXISTS timescaledb;
CREATE SCHEMA ts AUTHORIZATION ts;
GRANT USAGE ON SCHEMA ts TO ts_collector, ts_viewer;
EOSQL
