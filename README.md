# API Aggregator

An ASP.NET Core API that combines results from three external services into a
single, filterable response:

- [Open-Meteo](https://open-meteo.com/en/docs) for current weather.
- [Hacker News](https://hn.algolia.com/api) for news stories.
- [GitHub](https://docs.github.com/en/rest/search/search#search-repositories) for repositories.

The project is a demo built with .NET 10. See [STEPS.md](./STEPS.md) for
development notes.

## Requirements

- .NET 10 SDK.
- Internet access to reach the external APIs.

## Run locally

From the repository root, configure the demo login and a JWT signing key.
For example, in PowerShell:

```powershell
$env:Jwt__SigningKey = Read-Host "Enter a random signing key (at least 32 characters)"
$env:Jwt__DemoUser = Read-Host "Enter a demo username"
$env:Jwt__DemoPassword = Read-Host "Enter a demo password"
dotnet run --project src\ApiAggregator.Api --launch-profile http
```

These environment variables apply to the current terminal and its child
processes. Use a strong random signing key and password, and do not commit them
to the repository. The login is intended for demonstration, not production
user management.

The HTTP profile listens on `http://localhost:5172`. The `https` launch profile
also provides `https://localhost:7148`; you may need
`dotnet dev-certs https --trust` to trust the local development certificate.

## API documentation

When running in the **Development** environment, open:

- Interactive Scalar UI: <http://localhost:5172/scalar/v1>
- OpenAPI JSON: <http://localhost:5172/openapi/v1.json>

The launch profiles select Development automatically. Scalar uses the OpenAPI
document; it is not Swagger UI.

## Authenticate and make requests

`POST /api/auth/token` exchanges the configured demo credentials for a JWT.
The aggregation and statistics endpoints require that token as a Bearer token.
For example, in the same PowerShell terminal:

```powershell
$body = @{
    username = $env:Jwt__DemoUser
    password = $env:Jwt__DemoPassword
} | ConvertTo-Json

$token = Invoke-RestMethod -Method Post `
    -Uri "http://localhost:5172/api/auth/token" `
    -ContentType "application/json" -Body $body

$headers = @{ Authorization = "Bearer $($token.accessToken)" }

Invoke-RestMethod -Uri "http://localhost:5172/api/aggregation?search=dotnet&location=Athens&limit=10" `
    -Headers $headers

Invoke-RestMethod -Uri "http://localhost:5172/api/statistics" `
    -Headers $headers
```

Alternatively, send the login request in Scalar and use the returned
`accessToken` for authenticated requests. Tokens expire according to
`Jwt:ExpiryMinutes`; request a new one when it expires.

## Endpoints

| Method | Path | Authentication | Description |
| --- | --- | --- | --- |
| POST | `/api/auth/token` | No | Accepts `username` and `password`; returns `accessToken` and `expiresAt`. |
| GET | `/api/aggregation` | Bearer token | Fetches, filters and combines provider results. |
| GET | `/api/statistics` | Bearer token | Returns request counts, failures and response-time statistics per external API. |

### Aggregation parameters

All parameters are optional:

| Parameter | Default | Description |
| --- | --- | --- |
| `search` | `dotnet` | Search term for Hacker News and GitHub, 1–100 characters. |
| `location` | `Athens` | Location for weather, 1–100 characters. |
| `category` | all | Filter providers by category: `weather`, `news`, or `repositories` (case-insensitive). |
| `from` | none | Inclusive earliest item date, as a date-time with offset. |
| `to` | none | Inclusive latest item date, as a date-time with offset. |
| `sortBy` | `Date` | `Date` or `Relevance`. |
| `order` | `Desc` | `Asc` or `Desc`. |
| `limit` | `20` | Maximum items returned, from 1 to 100. |

If both dates are supplied, `from` must not be later than `to`. For example:

```text
GET /api/aggregation?category=news&search=dotnet&sortBy=Relevance&order=Desc&limit=5
```

The response contains `generatedAt`, `totalItems`, `providers`, and `items`.
`totalItems` counts matching items **before** the limit is applied. Each
provider has a status:

- `live`: fetched from the external API.
- `cached`: served from the fresh cache.
- `stale`: the provider failed and a previous result was available.
- `failed`: the provider failed and no fallback was available.

A provider failure does not necessarily fail the entire aggregation request;
inspect `providers` for individual status and error details. Invalid query
parameters return `400`; missing or invalid authentication returns `401`.

## Configuration and behavior

Settings are defined in `src\ApiAggregator.Api\appsettings.json` and may be
overridden by environment variables using `__` between section names.

| Section | Purpose |
| --- | --- |
| `Provider:Weather`, `Provider:News`, `Provider:GitHub` | External API URLs and result limits. |
| `Aggregation` | Fresh cache duration (default 5 minutes) and stale fallback duration (default 1 hour). |
| `Statistics` | Fast/slow response thresholds and sample retention. |
| `PerformanceMonitor` | Monitoring interval, recent window, anomaly threshold and minimum request count. |
| `Jwt` | Issuer, audience, signing key, token expiry and demo credentials. |

Providers are called concurrently. Their HTTP clients use timeouts, retries and
circuit breakers. Cache and statistics are in memory and are lost when the
application restarts. Statistics count outgoing HTTP calls, not cached results;
the background monitor logs anomalies based on recent versus overall response
times.

The application validates its configuration at startup. Check the `Jwt`
settings if startup reports invalid options: the signing key must be at least
32 characters, credentials must be nonempty, and expiry must be 1–1440 minutes.

## Tests

From the repository root:

```powershell
dotnet test
```

The xUnit tests cover aggregation, provider response parsing, statistics and
performance monitoring. If the running application locks build output on
Windows, stop it before running the command.
