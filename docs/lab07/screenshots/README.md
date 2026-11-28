# Докази для здачі

Знімки не створено: реального запуску не було. Збережіть чотири обов'язкові докази:

1. `01-polly-events.png`: Aspire Metrics → Polly → resilience.polly.strategy.events, event.name OnRetry / OnCircuitOpened; запустіть Test-Lab07Resilience.ps1 з EnableFaults.
2. `02-business.png`: створіть 2–3 замовлення через Orders Swagger (`http://localhost:5082/swagger`) з дійсним CustomerId, GameId і Quantity. Metrics → Orders.Api → orders.created, order.status; окремо orders.operation.duration.
3. `03-redis-degraded.png`: Dashboard Stop redis, `Invoke-RestMethod http://localhost:5082/health/ready | ConvertTo-Json -Depth 8` — очікується Degraded, HTTP 200; `/health/live` 200. Перевірити читання гри з БД (не тільки L1 hit), Start redis.
4. `04-resources.png`: Dashboard Resources зі статусами ресурсів; не приховувати помилки. Якщо HTTP health у Aspire показує Healthy при Degraded, пояснити 200 і додати JSON.

Додатково: Stop SQL → `./scripts/Verify-Lab07.ps1 -Expected Unhealthy` (liveness 200, readiness 503), потім Start; Stop Mongo → аналогічно `-ServiceUrl http://localhost:5084`; Reviews Stop → частковий GET, потім Start. Для breakpoint breaker перевірити OnCircuitOpened/HalfOpened/Closed після серії запитів. Показати CSV експерименту та гістограму. Ні бази, ні volumes не видаляти.
