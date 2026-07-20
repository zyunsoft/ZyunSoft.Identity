include .env
-include .env.local

.EXPORT_ALL_VARIABLES:

COMPOSE ?= docker compose
COMPOSE_FILES ?= -f docker-compose.yml
SERVICE ?= identity-dev
CONTAINER_NAME ?= zyunsoft_identity_dev
WORKDIR ?= /workspace
SERVICE_IMAGE ?= zyunsoft/identity-service:dev

ifeq ($(IN_DEVCONTAINER),1)
UP_DEPS ?=
UPDATE_DEPS ?=
SHELL_CMD ?= bash
RUN_CMD ?= bash -lc
else
UP_DEPS ?= up
UPDATE_DEPS ?= ensure-up
SHELL_CMD ?= $(COMPOSE) $(COMPOSE_FILES) exec $(SERVICE) bash
RUN_CMD ?= $(COMPOSE) $(COMPOSE_FILES) exec $(SERVICE) bash -lc
endif

.PHONY: up stop down ensure-up shell inspect watch-kill update db-migrate client-publish service-build-image service-push-image service-remove-image service-publish

watch: $(UP_DEPS)
	$(RUN_CMD) 'cd src/ZyunSoft.Identity.Service && dotnet watch'

watch-kill: $(UPDATE_DEPS)
	$(RUN_CMD) 'for group in $$(ps -C dotnet -o pgid=,args= | sed -n -E "s/^[[:space:]]*([0-9]+)[[:space:]]+dotnet watch$$/\\1/p" | sort -u); do kill -KILL -- "-$$group"; done'

up: stop
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(SERVICE)); пропускаю up.'
else
	$(COMPOSE) $(COMPOSE_FILES) up -d --build --force-recreate $(SERVICE)
endif

stop:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(SERVICE)); пропускаю stop.'
else
	$(COMPOSE) $(COMPOSE_FILES) stop $(SERVICE)
endif

down:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(SERVICE)); пропускаю down.'
else
	$(COMPOSE) $(COMPOSE_FILES) down
endif

ensure-up:
ifeq ($(IN_DEVCONTAINER),1)
	@:
else
	$(COMPOSE) $(COMPOSE_FILES) up -d $(SERVICE)
endif

shell: up
	$(SHELL_CMD)

inspect:
	docker inspect $(CONTAINER_NAME) --format '{{ index .Config.Labels "traefik.http.routers.zyunsoft_identity_secure.rule" }}'

update: $(UPDATE_DEPS)
	$(RUN_CMD) 'dotnet tool restore --tool-manifest dotnet-tools.json && dotnet tool run dotnet-outdated -- --upgrade ZyunSoft.Identity.sln && yarn up "*"'

db-migrate: $(UP_DEPS)
	$(RUN_CMD) 'dotnet run --project src/ZyunSoft.Identity.Migrator/ZyunSoft.Identity.Migrator.csproj -- up'

service-publish: service-build-image service-push-image service-remove-image

service-build-image:
	docker build --target runtime -t "$(SERVICE_IMAGE)" .

service-push-image:
	docker push "$(SERVICE_IMAGE)"

service-remove-image:
	docker rmi "$(SERVICE_IMAGE)"

client-publish: $(UP_DEPS)
	mkdir -p ./.packages
	rm -f ./.packages/*.nupkg
	$(RUN_CMD) 'dotnet pack src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj -c Release -o $(WORKDIR)/.packages'
	$(RUN_CMD) 'dotnet nuget push "$(WORKDIR)/.packages/ZyunSoft.Identity.ApiClient.*.nupkg" --source "$(NUGET_SOURCE)" --api-key "$(NUGET_API_KEY)" --skip-duplicate'
