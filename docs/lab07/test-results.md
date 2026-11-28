# Результати перевірки Lab07

## Доступність інструментів

```text
$ dotnet --info
bash: line 1: dotnet: command not found
exit=127
$ dotnet tool restore
bash: line 1: dotnet: command not found
exit=127
$ dotnet restore Platform.slnx
bash: line 1: dotnet: command not found
exit=127
$ dotnet build Platform.slnx
bash: line 1: dotnet: command not found
exit=127
$ dotnet test Platform.slnx
bash: line 1: dotnet: command not found
exit=127
$ docker info
bash: line 1: docker: command not found
exit=127
$ pwsh --version
bash: line 1: pwsh: command not found
exit=127
```

## Статичні перевірки

```text
PASS Solution project inventory: 22
PASS Project references resolve
PASS No project-reference cycle
PASS JSON parses
PASS 01 Standard HTTP handler, remove before custom
PASS 02 native gRPC retry named methods
PASS 03 resilience + circuit state
PASS 04 per-service policy and justification
PASS 05 Redis degradation + L1/L2 + cache bypass
PASS 05 Orders used service cache factory
PASS 06 Orders counter registration and usage
PASS 07 Orders histogram/gauge
PASS 08 Orders database health registration
PASS 09 Orders Redis health registration
PASS 10 Orders standard gRPC server health
PASS 05 Catalog used service cache factory
PASS 06 Catalog counter registration and usage
PASS 07 Catalog histogram/gauge
PASS 08 Catalog database health registration
PASS 09 Catalog Redis health registration
PASS 10 Catalog standard gRPC server health
PASS 05 Reviews used service cache factory
PASS 06 Reviews counter registration and usage
PASS 07 Reviews histogram/gauge
PASS 08 Reviews database health registration
PASS 09 Reviews Redis health registration
PASS 10 Reviews standard gRPC server health
PASS 06 OTLP Meter export configuration
PASS 09 Redis PING and no startup hard dependency
PASS 10 named gRPC health clients
PASS 11 filtered probes and sanitized JSON
PASS 12 AppHost health and DB startup barriers
PASS Previous parallel aggregate + partial
PASS Prior routes retained
PASS No env, bin, obj
PASS All original files preserved
PASS Original DB scripts and migrations preserved byte for byte
PASS Original tests preserved byte for byte
Original files: 284, identical: 262, modified: 22, missing: 0
Structural checks: 38/38; runtime NOT verified.
```

Нові xUnit сценарії: 6 resilience/health, 3 випадки HTTP retry, 3 MeterListener. Підготовлені, не виконані. Старі тести збережені. Не виміряно p95, retry counts, реальні health/OTLP, доступність БД, native retry, startup; див. resilience-results.md. Статичні assertions перевіряють структуру, не компілятор.
