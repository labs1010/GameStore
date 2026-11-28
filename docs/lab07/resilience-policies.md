# Політики стійкості Lab07

| Параметр | Orders | Catalog | Reviews |
|---|---:|---:|---:|
| HTTP повторів після першої спроби | 3 | 5 | 1 |
| Початкова затримка, мс | 500 | 500 | 500 |
| FailureRatio | 0.3 | 0.3 | 0.7 |
| MinimumThroughput | 10 | 10 | 5 |
| SamplingDuration, с | 30 | 30 | 30 |
| BreakDuration, с | 15 | 15 | 15 |
| HTTP AttemptTimeout, с | 3 | 3 | 2 |
| HTTP TotalRequestTimeout, с | 20 | 40 | 5 |
| gRPC MaxAttempts (включно з першою) | 4 | 4 | 2 |
| gRPC deadline, с | 12 | 15 | 4 |

Orders — обов'язковий: без нього 503; Catalog — критичний для повноти, але історичні позиції замовлення залишаються, тому можливий частковий 200; Reviews — необов'язковий, швидко повертаємо часткову відповідь. Catalog total 40 с замість 35: 6 спроб × 3 с + номінальні затримки 0.5+1+2+4+8=15.5 с; jitter може змінити фактичний бюджет. Загальний таймаут завжди обмежує останню спробу.

HTTP: `RemoveAllResilienceHandlers` перед індивідуальним Standard Handler, exponential backoff і jitter; unsafe методи без повторів. gRPC: повтори лише явно названих RPC читання, `Unavailable` та `ResourceExhausted`. Deadline охоплює всі native retries; DeadlineExceeded не повторюється. Для Reviews один deadline на сторінки. Нативний retry не є Polly OnRetry: для доказу OnRetry використати HTTP-режим; для gRPC — logs Grpc.Net.Client, spans та Polly breaker. Транспортний Standard Handler для gRPC без повторів POST, 65/70 с, sampling 150 с; логічний deadline коротший. Singleton GrpcResilience розмикає ланцюг за підсумковими RpcException. Health clients окремі, без стандартного бізнес-handler, deadline 2 с. Немає подвійного retry.

```mermaid
flowchart TD
 A[HTTP] --> B[Rate limiter] --> C[Total timeout] --> D[Retry] --> E[Circuit breaker] --> F[Attempt timeout] --> G[HTTP transport]
 H[gRPC read] --> I[Logical circuit breaker] --> J[Native retry within deadline] --> K[HTTP transport, POST without retry]
```
```mermaid
stateDiagram-v2
 [*] --> Closed
 Closed --> Open: поріг збоїв
 Open --> HalfOpen: BreakDuration минув
 HalfOpen --> Closed: успіх проби
 HalfOpen --> Open: збій проби
```

Fail-fast — відкритий breaker не викликає залежність. Jitter розсіює повтори у часі, щоб багато клієнтів не утворювали одночасний сплеск (thundering herd). Пороги навчальні, не production SLA. Політики не гарантують покращення; виміряти за однакового навантаження.
