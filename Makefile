include .env
-include .env.local

.EXPORT_ALL_VARIABLES:

COMPOSE ?= docker compose
COMPOSE_FILES ?= -f docker-compose.yml
SERVICE ?= identity-dev
CONTAINER_NAME ?= zyunsoft_identity_dev
WORKDIR ?= /workspace
SERVICE_IMAGE ?= zyunsoft/identity-service:dev
SERVICE_VERSION ?= dev
SERVICE_REVISION ?= $(shell git rev-parse --short HEAD 2>/dev/null || echo unknown)
CLIENT_VERSION ?= 0.1.0
SOLUTION ?= ZyunSoft.Identity.slnx
SERVICE_PROJECT ?= src/ZyunSoft.Identity.Service/ZyunSoft.Identity.Service.csproj
CLIENT_PROJECT ?= src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj
MIGRATOR_PROJECT ?= src/ZyunSoft.Identity.Migrator/ZyunSoft.Identity.Migrator.csproj

ifeq ($(IN_DEVCONTAINER),1)
ENSURE_UP ?=
SHELL_CMD ?= bash
RUN_CMD ?= bash -lc
else
ENSURE_UP ?= ensure-up
SHELL_CMD ?= $(COMPOSE) $(COMPOSE_FILES) exec $(SERVICE) bash
RUN_CMD ?= $(COMPOSE) $(COMPOSE_FILES) exec $(SERVICE) bash -lc
endif

.DEFAULT_GOAL := help

.PHONY: help
help:
	@printf '%s\n' \
		'Робоче середовище:' \
		'  make up                 Запустити devcontainer без пересоздання' \
		'  make rebuild            Явно перебудувати й пересоздати devcontainer' \
		'  make shell              Відкрити shell у devcontainer' \
		'' \
		'Розробка (запускайте в окремих терміналах):' \
		'  make watch-service      dotnet watch лише для сервісу' \
		'  make watch-frontend     Vite watch лише для frontend-ресурсів' \
		'  make run-service        Запустити сервіс без watch' \
		'  make watch-kill         Зупинити всі процеси dotnet watch у контейнері' \
		'' \
		'Перевірка та збірка:' \
		'  make build              Зібрати всю solution' \
		'  make build-service      Зібрати лише вебсервіс та його залежності' \
		'  make build-client       Зібрати лише ApiClient' \
		'  make build-frontend     Зібрати лише frontend' \
		'  make test               Запустити тести solution' \
		'  make format             Форматувати .NET і frontend' \
		'' \
		'Залежності та база даних:' \
		'  make restore            Відновити .NET та frontend-залежності' \
		'  make update             Оновити .NET та frontend-пакети' \
		'  make db-migrate         Застосувати міграції' \
		'' \
		'Перевірка release-артефактів:' \
		'  make client-pack         Зібрати NuGet ApiClient у .packages (CLIENT_VERSION=x.y.z)' \
		'  make service-build-image Зібрати production Docker image'

# Не зупиняє й не пересоздає контейнер, якщо він уже працює.
.PHONY: up
up:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(SERVICE)); пропускаю up.'
else
	$(COMPOSE) $(COMPOSE_FILES) up -d $(SERVICE)
endif

# Використовуйте лише після зміни Dockerfile, базового образу або compose-конфігурації.
.PHONY: rebuild
rebuild:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Перебудову devcontainer потрібно запускати з хоста.'
else
	$(COMPOSE) $(COMPOSE_FILES) up -d --build --force-recreate $(SERVICE)
endif

.PHONY: stop
stop:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(SERVICE)); пропускаю stop.'
else
	$(COMPOSE) $(COMPOSE_FILES) stop $(SERVICE)
endif

.PHONY: down
down:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(SERVICE)); пропускаю down.'
else
	$(COMPOSE) $(COMPOSE_FILES) down
endif

.PHONY: ensure-up
ensure-up:
ifeq ($(IN_DEVCONTAINER),1)
	@:
else
	$(COMPOSE) $(COMPOSE_FILES) up -d $(SERVICE)
endif

.PHONY: shell
shell: $(ENSURE_UP)
	$(SHELL_CMD)

.PHONY: inspect
inspect:
	docker inspect $(CONTAINER_NAME) --format '{{ index .Config.Labels "traefik.http.routers.zyunsoft_identity_secure.rule" }}'

.PHONY: restore
restore: restore-dotnet restore-frontend

.PHONY: restore-dotnet
restore-dotnet: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet restore $(SOLUTION)'

.PHONY: restore-frontend
restore-frontend: $(ENSURE_UP)
	$(RUN_CMD) 'yarn install --immutable'

.PHONY: build
build: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet build $(SOLUTION) --no-restore'

.PHONY: build-service
build-service: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet build $(SERVICE_PROJECT) --no-restore'

.PHONY: build-client
build-client: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet build $(CLIENT_PROJECT) --no-restore'

.PHONY: build-migrator
build-migrator: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet build $(MIGRATOR_PROJECT) --no-restore'

.PHONY: build-frontend
build-frontend: $(ENSURE_UP)
	$(RUN_CMD) 'yarn build'

.PHONY: test
test: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet test $(SOLUTION) --no-restore'

.PHONY: format
format: format-dotnet format-frontend

.PHONY: format-dotnet
format-dotnet: restore-dotnet
	$(RUN_CMD) 'dotnet format $(SOLUTION) --no-restore'

.PHONY: format-frontend
format-frontend: $(ENSURE_UP)
	$(RUN_CMD) 'yarn format'

# Зворотна сумісність: make watch запускає лише backend.
.PHONY: watch
watch: watch-service

.PHONY: watch-service
watch-service: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet watch --project $(SERVICE_PROJECT) --no-hot-reload'

.PHONY: watch-frontend
watch-frontend: $(ENSURE_UP)
	$(RUN_CMD) 'yarn watch'

.PHONY: run-service
run-service: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet run --project $(SERVICE_PROJECT) --no-build'

.PHONY: watch-kill
watch-kill: $(ENSURE_UP)
	$(RUN_CMD) 'for pgid in $$(ps -eo pgid=,args= | awk "\$$2 == \"dotnet\" && \$$3 == \"watch\" { print \$$1 }" | sort -u); do kill -KILL -- "-$$pgid" 2>/dev/null || true; done'

.PHONY: update
update: update-dotnet update-frontend

.PHONY: update-dotnet
update-dotnet: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet tool restore --tool-manifest dotnet-tools.json && dotnet tool run dotnet-outdated -- --upgrade $(SOLUTION)'

.PHONY: update-frontend
update-frontend: $(ENSURE_UP)
	$(RUN_CMD) 'yarn up "*"'

.PHONY: db-migrate
db-migrate: $(ENSURE_UP)
	$(RUN_CMD) 'dotnet run --project $(MIGRATOR_PROJECT) -- up'

.PHONY: service-publish
service-publish: service-build-image service-push-image service-remove-image

.PHONY: service-build-image
service-build-image:
	docker build --target runtime \
		--build-arg VERSION="$(SERVICE_VERSION)" \
		--build-arg REVISION="$(SERVICE_REVISION)" \
		-t "$(SERVICE_IMAGE)" .

.PHONY: service-push-image
service-push-image:
	docker push "$(SERVICE_IMAGE)"

.PHONY: service-remove-image
service-remove-image:
	docker rmi "$(SERVICE_IMAGE)"

.PHONY: client-pack
client-pack: $(ENSURE_UP)
	mkdir -p ./.packages
	rm -f ./.packages/*.nupkg
	$(RUN_CMD) 'dotnet pack $(CLIENT_PROJECT) -c Release -p:Version=$(CLIENT_VERSION) -o $(WORKDIR)/.packages'

.PHONY: client-publish
client-publish: client-pack
	$(RUN_CMD) 'dotnet nuget push "$(WORKDIR)/.packages/ZyunSoft.Identity.ApiClient.*.nupkg" --source "$(NUGET_SOURCE)" --api-key "$(NUGET_API_KEY)" --skip-duplicate'
