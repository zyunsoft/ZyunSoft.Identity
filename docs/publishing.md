# Публікація артефактів

Репозиторій публікує NuGet-клієнт і Docker image окремими тегами.

## ApiClient

Створіть і надішліть тег:

```bash
git tag api-client/v0.2.0
git push origin api-client/v0.2.0
```

GitHub Actions збере `ZyunSoft.Identity.ApiClient` та опублікує його в приватний
GitHub Packages registry організації `zyunsoft`.

Для локальної перевірки пакета:

```bash
make client-pack CLIENT_VERSION=0.2.0
```

## Сервіс

Створіть і надішліть тег:

```bash
git tag service/v0.2.0
git push origin service/v0.2.0
```

GitHub Actions опублікує multi-architecture image:

```text
ghcr.io/zyunsoft/zyunsoft.identity:0.2.0
ghcr.io/zyunsoft/zyunsoft.identity:latest
```

Для локальної перевірки image:

```bash
make service-build-image SERVICE_IMAGE=zyunsoft.identity:local SERVICE_VERSION=local
```

## Доступ

Публікація з GitHub Actions використовує `GITHUB_TOKEN` і не потребує секретів у
репозиторії. Після першої публікації у GitHub потрібно залишити package та image
приватними й надати читання потрібним репозиторіям або командам.

Для локального встановлення приватного NuGet-пакета чи завантаження приватного
image використовуйте GitHub classic PAT із правом `read:packages`.

## Міграції

Image містить сервіс і мігратор. Під час deployment спочатку запускайте окремий
одноразовий контейнер мігратора, а після його успіху — репліки сервісу. Не
запускайте міграції в entrypoint сервісу: так кілька реплік не змагатимуться за
одну схему бази даних.
