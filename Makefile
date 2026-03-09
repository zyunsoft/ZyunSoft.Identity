DOTNET_VERSION ?= 10.0
NODE_MAJOR ?= 25
COMPOSE ?= docker compose
SERVICE_IMAGE ?= zyunsoft/identity-service:dev
NUGET_SOURCE ?= https://api.nuget.org/v3/index.json
NUGET_API_KEY ?=
ENV_FILES ?= --env-file .env --env-file .env.local
DEV_COMPOSE_FILES ?= -f docker-compose.shared.yml -f docker-compose.yml
PROD_COMPOSE_FILES ?= -f docker-compose.shared.yml -f docker-compose.prod.yml

.PHONY: start-dev stop-dev dev-shell publish-client build-service-image push-service-image remove-service-image publish-service pull-service up-service deploy-service stop-service

start-dev: stop-service
	$(COMPOSE) $(ENV_FILES) $(DEV_COMPOSE_FILES) up -d --build identity-dev

stop-dev:
	$(COMPOSE) $(ENV_FILES) $(DEV_COMPOSE_FILES) stop identity-dev

dev-shell: start-dev
	$(COMPOSE) $(ENV_FILES) $(DEV_COMPOSE_FILES) exec identity-dev bash

publish-service: build-service-image push-service-image remove-service-image

build-service-image:
	docker build --target runtime -t $(SERVICE_IMAGE) .

push-service-image:
	docker push $(SERVICE_IMAGE)

remove-service-image:
	docker rmi $(SERVICE_IMAGE)

deploy-service: pull-service up-service

pull-service:
	$(COMPOSE) $(ENV_FILES) $(PROD_COMPOSE_FILES) pull

up-service:
	$(COMPOSE) $(ENV_FILES) $(PROD_COMPOSE_FILES) up -d

stop-service:
	$(COMPOSE) $(ENV_FILES) $(PROD_COMPOSE_FILES) stop identity-prod

publish-client:
	rm -rf ./.packages
	mkdir -p ./.packages
	$(COMPOSE) $(ENV_FILES) $(DEV_COMPOSE_FILES) run --rm identity-dev dotnet pack src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj -c Release -o /workspace/.packages
	$(COMPOSE) $(ENV_FILES) $(DEV_COMPOSE_FILES) run --rm identity-dev dotnet nuget push "/workspace/.packages/*.nupkg" --source $(NUGET_SOURCE) --api-key $(NUGET_API_KEY) --skip-duplicate
