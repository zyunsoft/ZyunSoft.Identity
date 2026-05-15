include .env
-include .env.local

.EXPORT_ALL_VARIABLES:

COMPOSE ?= docker compose
DEV_COMPOSE_FILES ?= -f docker-compose.shared.yml -f docker-compose.yml
PROD_COMPOSE_FILES ?= -f docker-compose.shared.yml -f docker-compose.prod.yml
DEV_SERVICE ?= identity-dev
DEV_CONTAINER_NAME ?= zyunsoft_identity_dev
DEV_WORKDIR ?= /workspace

ifeq ($(IN_DEVCONTAINER),1)
DEV_UP_DEPS ?=
DEV_SHELL ?= bash
DEV_RUN ?= bash -lc
else
DEV_UP_DEPS ?= dev-up
DEV_SHELL ?= $(COMPOSE) $(DEV_COMPOSE_FILES) exec $(DEV_SERVICE) bash
DEV_RUN ?= $(COMPOSE) $(DEV_COMPOSE_FILES) exec $(DEV_SERVICE) bash -lc
endif

.PHONY: dev-up dev-stop dev-down dev-shell dev-inspect db-migrate client-publish service-build-image service-push-image service-remove-image service-publish service-pull service-up service-deploy service-stop

watch: $(DEV_UP_DEPS)
	$(DEV_RUN) 'cd src/ZyunSoft.Identity.Service && dotnet watch'

dev-up: dev-stop
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(DEV_SERVICE)); пропускаю dev-up.'
else
	$(COMPOSE) $(DEV_COMPOSE_FILES) up -d --build --force-recreate $(DEV_SERVICE)
endif

dev-stop:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(DEV_SERVICE)); пропускаю dev-stop.'
else
	$(COMPOSE) $(DEV_COMPOSE_FILES) stop $(DEV_SERVICE)
endif

dev-down:
ifeq ($(IN_DEVCONTAINER),1)
	@printf '%s\n' 'Вже всередині devcontainer ($(DEV_SERVICE)); пропускаю dev-down.'
else
	$(COMPOSE) $(DEV_COMPOSE_FILES) down
endif

dev-shell: dev-up
	$(DEV_SHELL)

dev-inspect:
	docker inspect $(DEV_CONTAINER_NAME) --format '{{ index .Config.Labels "traefik.http.routers.platform-identity-dev-secure.rule" }}'

db-migrate:
	$(COMPOSE) --profile migrations -f docker-compose.shared.yml run --rm --no-deps flyway

service-publish: service-build-image service-push-image service-remove-image

service-build-image:
	docker build --target runtime -t "$(SERVICE_IMAGE)" .

service-push-image:
	docker push "$(SERVICE_IMAGE)"

service-remove-image:
	docker rmi "$(SERVICE_IMAGE)"

service-deploy: service-pull service-up

service-pull:
	$(COMPOSE) $(PROD_COMPOSE_FILES) pull

service-up:
	$(COMPOSE) $(PROD_COMPOSE_FILES) up -d --force-recreate

service-down:
	$(COMPOSE) $(PROD_COMPOSE_FILES) down identity-prod

client-publish: $(DEV_UP_DEPS)
	mkdir -p ./.packages
	rm -f ./.packages/*.nupkg
	$(DEV_RUN) 'dotnet pack src/ZyunSoft.Identity.Contracts/ZyunSoft.Identity.Contracts.csproj -c Release -o $(DEV_WORKDIR)/.packages'
	$(DEV_RUN) 'dotnet pack src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj -c Release -o $(DEV_WORKDIR)/.packages'
	$(DEV_RUN) 'dotnet nuget push "$(DEV_WORKDIR)/.packages/ZyunSoft.Identity.Contracts.*.nupkg" --source "$(NUGET_SOURCE)" --api-key "$(NUGET_API_KEY)" --skip-duplicate'
	$(DEV_RUN) 'dotnet nuget push "$(DEV_WORKDIR)/.packages/ZyunSoft.Identity.ApiClient.*.nupkg" --source "$(NUGET_SOURCE)" --api-key "$(NUGET_API_KEY)" --skip-duplicate'
