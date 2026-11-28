# Докази (потрібно отримати локально)

1. `kubectl -n gamestore-lab10-auto get pods,services` після справжнього aspirate apply.
2. `kubectl -n gamestore-lab10 get pods,services` після ручного деплою.
3. Verify: HTTP 200 `/api/products` і реальні товари; без токена/пароля на екрані.
4. Дві готові репліки Catalog і Gateway; Pod до/після Recovery.
5. Readiness 503, liveness 200, Pod Running/NotReady, порожні Ready endpoints, відновлення.
6. ConfigMap marker після rollout restart, `kubectl get secret` (лише назви), PVC та завершений Job.

Знімки відсутні: кластер у середовищі створення архіву недоступний. Не підміняти доказами з інших лабораторних.
