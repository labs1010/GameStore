# Endpoints

## Auth та Users

| Method | Route | Доступ |
|---|---|---|
| POST | /auth/register | Anonymous |
| POST | /auth/login | Anonymous |
| POST | /auth/refresh-token | Anonymous |
| POST | /auth/revoke-token | Admin або Owner / Authenticated згідно атрибутів контролера |
| POST | /auth/logout | Admin або Owner / Authenticated згідно атрибутів контролера |
| POST | /auth/verify-email | Anonymous |
| POST | /auth/resend-verification | Anonymous |
| POST | /auth/forgot-password | Anonymous |
| POST | /auth/reset-password | Anonymous |
| POST | /auth/change-password | Admin або Owner / Authenticated згідно атрибутів контролера |
| GET | /users | Admin або Owner / Authenticated згідно атрибутів контролера |
| GET | /users/{{userId}} | Admin або Owner / Authenticated згідно атрибутів контролера |
| PUT | /users/{{userId}} | Admin або Owner / Authenticated згідно атрибутів контролера |
| DELETE | /users/{{userId}} | Admin або Owner / Authenticated згідно атрибутів контролера |
| GET | /users/{{userId}}/refresh-tokens | Admin або Owner / Authenticated згідно атрибутів контролера |
| GET | /users/{{userId}}/roles | Admin або Owner / Authenticated згідно атрибутів контролера |
| POST | /users/{{userId}}/roles | Admin або Owner / Authenticated згідно атрибутів контролера |
| DELETE | /users/{{userId}}/roles/User | Admin або Owner / Authenticated згідно атрибутів контролера |

## Бізнес API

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

Збережено /api/orders, /api/games, /api/products, /api/reviews, /api/aggregator/orders/{id}/full. Додано /orders, /products, /payments через Gateway.
