include .env
-include .env.local

.EXPORT_ALL_VARIABLES:

COMPOSE ?= docker compose
DEV_COMPOSE_FILES ?= -f docker-compose.shared.yml -f docker-compose.yml
PROD_COMPOSE_FILES ?= -f docker-compose.shared.yml -f docker-compose.prod.yml

.PHONY: dev-start dev-stop dev-down dev-shell dev-inspect db-migrate client-publish service-build-image service-push-image service-remove-image service-publish service-pull service-up service-deploy service-stop

dev-start: dev-stop
	$(COMPOSE) $(DEV_COMPOSE_FILES) up -d --build --force-recreate identity-dev

dev-stop:
	$(COMPOSE) $(DEV_COMPOSE_FILES) stop identity-dev

dev-down:
	$(COMPOSE) $(DEV_COMPOSE_FILES) down

dev-shell: dev-start
	$(COMPOSE) $(DEV_COMPOSE_FILES) exec identity-dev bash

dev-inspect:
	docker inspect zyunsoft_identity_dev --format '{{ index .Config.Labels "traefik.http.routers.platform-identity-dev-secure.rule" }}'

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

service-stop:
	$(COMPOSE) $(PROD_COMPOSE_FILES) stop identity-prod

client-publish: dev-start
	rm -f ./.packages/*.nupkg
	$(COMPOSE) $(DEV_COMPOSE_FILES) exec identity-dev dotnet pack src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj -c Release -o /workspace/.packages
	$(COMPOSE) $(DEV_COMPOSE_FILES) exec identity-dev dotnet nuget push "/workspace/.packages/*.nupkg" --source "$(NUGET_SOURCE)" --api-key "$(NUGET_API_KEY)" --skip-duplicate
