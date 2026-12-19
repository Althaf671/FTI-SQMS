.DEFAULT_GOAL := help
SCRIPTS := ./scripts

.PHONY: help setup run clean reset backup restore migrate-local

help: ## Tampilkan daftar perintah
	@grep -E '^[a-zA-Z_-]+:.*## ' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*## "}; {printf "  make %-14s %s\n", $$1, $$2}'

setup: ## Siapkan lingkungan lokal (.env + database)
	@$(SCRIPTS)/development/setup.sh

run: ## Jalankan aplikasi lokal. Opsi: ARGS="--watch"
	@$(SCRIPTS)/development/run.sh $(ARGS)

clean: ## Hapus bin/obj saja, database aman
	@$(SCRIPTS)/development/clean.sh --keep-db

reset: ## Reset total (backup, hapus db, setup ulang). Opsi: ARGS="--no-backup --yes"
	@$(SCRIPTS)/development/clean.sh $(ARGS)
	@$(SCRIPTS)/development/setup.sh

backup: ## Backup database ke backups/
	@$(SCRIPTS)/database/backup.sh

restore: ## Pulihkan database: make restore FILE=backups/xxx.sql.gz
	@$(SCRIPTS)/database/restore.sh $(FILE)

migrate-local: ## Jalankan migrasi lokal. Opsi: ARGS="--add NamaMigrasi --backup"
	@$(SCRIPTS)/database/migrate.local.sh $(ARGS)