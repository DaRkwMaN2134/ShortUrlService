# ShortUrlService API

REST API сервис для сокращения ссылок с аналитикой переходов, поддержкой анонимных и зарегистрированных пользователей, асинхронной обработкой кликов и отказоустойчивым кэшированием.

Проект написан для практики Clean Architecture, CQRS/MediatR, работы с PostgreSQL, фоновыми задачами и инфраструктурой.

## Стек

* **Backend:** C# / .NET 10, ASP.NET Core (Minimal API), MediatR, FluentValidation
* **БД:** PostgreSQL 16, EF Core (Code First, миграции)
* **Аутентификация:** JWT (`HttpOnly` cookie), `PasswordHasher`
* **Кэш и отказоустойчивость:** Redis (`IDistributedCache`), `IMemoryCache`, Polly v8 (`CircuitBreaker`, `Timeout`)
* **Асинхронность:** `System.Threading.Channels`, `BackgroundService`, `CancellationToken` сквозь все слои
* **Логирование:** Serilog (Console + File, rolling daily, `UseSerilogRequestLogging`)
* **Инфраструктура:** Docker, Docker Compose (multi-stage, сервис миграций), GitHub Actions (CI/CD, GHCR)
* **Тесты:** xUnit, Moq, `WebApplicationFactory`, Testcontainers (PostgreSQL)

## Архитектура

Проект разделён на 4 слоя по правилу зависимостей:

```text
ShortUrl.Domain         — сущности (User, Link, Click), интерфейсы репозиториев
ShortUrl.Application    — Use Cases (Commands/Queries, Handlers, Validators), DTO, Pipeline Behavior
ShortUrl.Infrastructure — AppDbContext, репозитории, парсер User-Agent, фоновые воркеры
ShortUrl.Presentation   — Minimal API эндпоинты, Middleware, GlobalExceptionHandler, wwwroot
```

* **CQRS / MediatR:** каждый сценарий вынесен в отдельный Use Case (`Shorten`, `Redirect`, `Buffer`, `Analytics`, `ClickUpdate`, `UserUpdate`, `AnonymousUserLogin`, `Register`, `Login`).
* **Валидация:** `FluentValidation` + `ValidationBehavior<TRequest, TResponse>` в пайплайне MediatR.
* **Обработка ошибок:** `IExceptionHandler` → `ProblemDetails` (`400` — валидация, `404` — не найдено, `499` — отмена запроса клиентом, `500` — остальное).

## Как запустить локально

1. Клонируйте репозиторий:
   ```bash
   git clone https://github.com
   cd ShortUrlService
   ```

2. Поднимите базу данных, сервис миграций и приложение:
   ```bash
   docker compose up -d --build
   ```
   Поднимаются `db` (PostgreSQL 16), `migrator` (применяет миграции EF Core и завершается) и `app` (`http://localhost:5000`).

3. Запустите тесты *(для интеграционных требуется запущенный Docker)*:
   ```bash
   dotnet test
   ```

> **Примечание:** Redis опционален — при недоступном Redis срабатывает локальный fallback (`IMemoryCache`) и Polly `CircuitBreaker`.

## Основные эндпоинты

### Инициализация анонимного пользователя
`POST /s/create`

Вызывается фронтендом при заходе на сайт. Создаёт/обновляет анонимного пользователя по `DeviceId` и устанавливает `HttpOnly`-куку `DeviceId`. Для залогиненного (при валидном `jwt-token`) возвращает `200 OK` без создания новой куки.

### Регистрация
`POST /register`

```json
// Request
{
  "userId": "qwerty",
  "username": "Ilya",
  "password": "password123"
}

// Response (200 OK)
// Устанавливает HttpOnly-куку jwt-token, удаляет DeviceId
```
Обновляет текущую анонимную запись `User` (по `DeviceId`) на месте: проставляет `UserId`, `Username`, `PasswordHash`, `IsRegistered = true`. Ссылки (`Link.CreatorId`) сохраняются.

### Вход в аккаунт
`POST /login`

```json
// Request
{
  "userId": "qwerty",
  "password": "password123"
}

// Response (200 OK)
// Устанавливает HttpOnly-куку jwt-token, удаляет DeviceId
// При неверных данных: 401 Unauthorized
```

### Выход
`GET /logout` — удаляет куку `jwt-token`.

### Создать короткую ссылку
`POST /shorten`

```json
// Request
{
  "longUrl": "https://example.com"
}

// Response (200 OK)
"aB3dE9xQp0"
```
Работает для анонимов (по `DeviceId`) и залогиненных (по `UserId`/PK из JWT). Если у пользователя уже есть ссылка на этот URL — возвращает существующий короткий код.

### Получить буфер ссылок
`GET /b/buffer` — возвращает последние 3 ссылки текущего пользователя.

### Аналитика по ссылке
`GET /{shortcode}/analytics` — возвращает агрегированные данные (количество кликов, уникальные IP, последние переходы).

### Перейти по короткой ссылке
`GET /s/{shortcode}` — создаёт запись `Click`, кладёт задачу в канал на фоновую обработку и делает `302 Found` на `redirect.html`. Страница `redirect.html` через `navigator.sendBeacon` отправляет клиентские метрики (разрешение, часовой пояс, локальное время, UTM) на `/api/click/update` и выполняет переход на оригинальный URL.

### Обновление данных пользователя
`POST /api/user/update` — обновляет `OS`, `Device`, `Resolution`, `IpAddress` и `LastSeenAt` одним `UPDATE`.

### Обновление клика с фронтенда
`POST /api/click/update` — принимает данные от `sendBeacon` и обновляет конкретный `Click` по `Id`.

## Особенности реализации

* **Генерация короткого кода:** SHA-256 → 7 байт → Base62 (9–10 символов). При коллизии к URL добавляется соль (`Guid`), до 5 попыток; при неудаче — `InvalidOperationException`.
* **Двойная идентификация и единый id:** Middleware проверяет JWT (через `AddJwtBearer` с чтением куки в `OnMessageReceived`) и кладёт в `Items` либо PK `User.Id` (claim `sub`), либо `DeviceId`. В эндпоинтах приоритет у `UserId`, а в репозиториях единый `string id` разбирается через `long.TryParse` (PK) / `Guid.TryParse` (аноним).
* **Защита от гонок в БД:** создание/обновление анонима — атомарный `INSERT ... ON CONFLICT ("DeviceId") DO UPDATE SET "LastSeenAt" = EXCLUDED."LastSeenAt"`; обновление кликов — частичные `ExecuteUpdateAsync` с `??`, чтобы параллельные запросы (фон и `sendBeacon`) не затирали поля друг друга.
* **Middleware и metadata:** `UseRouting` стоит до Middleware; Middleware отсекает статику, `.well-known`, несуществующие маршруты (`GetEndpoint() == null`) и эндпоинты с `SkipDeviceCheckAttribute` (редирект, сбор клика, логин, логаут).
* **Фоновая обработка через Channels:** `UnboundedChannelOptions` (`SingleReader = true`), `ChannelSenderWorker` читает `RedirectDTO` и вызывает `ClickInfoCollectionCommand`. При остановке `TryComplete()` закрывает канал, воркер дочитывает очередь (graceful shutdown).
* **Отказоустойчивый кэш UA:** `ClientInfoParser` (DeviceDetector.NET + Client Hints) проверяет Redis → при таймауте/ошибке переходит на локальный `IMemoryCache` → парсит заново. Для Redis настроены таймауты 150ms, `AbortOnConnectFail = false` и `ResiliencePipeline` с `CircuitBreaker` + `Timeout`.
* **Логирование переходов Polly:** колбэки `OnOpened`/`OnClosed` с `Interlocked.Exchange` пишут ровно одну запись при размыкании цепи и одну при восстановлении, без спама стектрейсами.
* **Отмена запросов (F5):** `CancellationToken` проброшен сквозь все слои до EF Core; `GlobalExceptionHandler` возвращает `499` для `OperationCanceledException`, а `UseSerilogRequestLogging` понижает уровень лога до `Debug`.
* **Очистка данных:** `CleanupBackgroundService` раз в сутки удаляет незарегистрированных пользователей без активности > 30 дней (`ExecuteDeleteAsync`), а также чистится кэш `DeviceDetector`.

## Тестирование

* **Юнит-тесты (`xUnit` + `Moq`):** логика хендлеров и генерация короткого кода.
* **Интеграционные тесты (`WebApplicationFactory` + `Testcontainers.PostgreSql`):**
  * полный пайплайн создания анонимного пользователя через `/s/create` с реальной БД, миграциями и проверкой `Set-Cookie: DeviceId`;
  * конкурентный тест: 100 одновременных запросов без кук → 100 уникальных пользователей в БД (проверка `ON CONFLICT` и пула соединений).

## CI/CD

Настроен пайплайн в **GitHub Actions**: при пуше и создании Pull Request автоматически запускаются сборка проекта и прогон всех тестов (включая интеграционные с Testcontainers), а при обновлении основной ветки собирается Docker-образ и публикуется в **GitHub Container Registry (GHCR)**.
