# Архітектура Kubernetes

```mermaid
flowchart LR
  Client -->|port-forward 8080:80| GW[Gateway Service]
  GW --> G1[Gateway Pod 1]
  GW --> G2[Gateway Pod 2]
  G1 --> C[Catalog Service]
  G2 --> C
  C --> C1[Catalog Pod 1]
  C --> C2[Catalog Pod 2]
  C1 --> SQL[(SQL Server PVC)]
  C2 --> SQL
  G1 --> O[Orders]
  G1 --> A[Aggregator]
  G1 --> R[Reviews]
  G1 --> AUTH[Auth]
  G1 --> P[Payments]
  O --> SQL
  AUTH --> SQL
  R --> M[(MongoDB PVC)]
  A -->|gRPC 8081| C
  A -->|gRPC| O
  A -->|gRPC| R
  C1 --> Redis[(Redis PVC)]
  C1 --> Rabbit[(RabbitMQ PVC)]
  J[Database-init Job] --> SQL
  J --> M
```

```mermaid
flowchart LR
  Deployment -->|replicas=2| P1[Pod app=catalog-api]
  Deployment --> P2[Pod app=catalog-api]
  Service -->|selector app=catalog-api| P1
  Service --> P2
  CM[ConfigMap] -->|envFrom| P1
  S[Secret] -->|envFrom| P1
```

```mermaid
flowchart TD
  Probe --> L[GET /health/live]
  L -->|200| Alive[Процес живий]
  L -->|збій| Restart[Перезапуск після порогу]
  Probe --> R[GET /health/ready]
  R -->|200| Ready[Трафік дозволено]
  R -->|503| NotReady[Pod без трафіку]
  NotReady -->|БД відновлена| Ready
```

Діаграми відображають проєктний ручний сценарій, не фактично спостережений кластер. `port-forward service/gateway` обирає один Pod через Kubernetes API; звичайний внутрішній Service розподіляє трафік між Ready endpoints.
