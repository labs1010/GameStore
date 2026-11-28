# Очікувана матриця доступу

| Endpoint | Permission | admin | manager | user | guest |
|---|---|---:|---:|---:|---:|
| GET /orders | orders:read | 200 | 200 | 200 | 403 |
| POST /orders | orders:create | 201 | 403 | 201 | 403 |
| PUT /orders/{id} | orders:update | 200 | 200 | 403 | 403 |
| DELETE /orders/{id} | orders:delete | 204 | 403 | 403 | 403 |
| POST /orders/{id}/approve | orders:approve | 204 | 204 | 403 | 403 |
| GET /products | products:read | 200 | 200 | 200 | 200 |
| POST /products | products:create | 201 | 403 | 403 | 403 |
| PUT /products/{id} | products:update | 200 | 200 | 403 | 403 |
| DELETE /products/{id} | products:delete | 204 | 403 | 403 | 403 |
| POST /products/{id}/publish | products:publish | 200 | 200 | 403 | 403 |
| GET /payments | payments:read | 200 | 403 | 403 | 403 |
| POST /payments/process | payments:process | 200 | 403 | 403 | 403 |
| POST /payments/refund | payments:refund | 200 | 403 | 403 | 403 |

Це очікувані результати за наявності коректних DTO, RowVersion і ownership. Фактичні HTTP-коди відсутні. Скрипт Test-Lab09Permissions.ps1 створює окремі тестові сутності (залишаються в навчальній БД) і зберігає actual.csv. Для user попередньо прив’яжіть verified issuer+sub до CustomerId. PUT /orders повертає 200, старий PUT /api/orders повертає 204.
