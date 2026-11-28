# Реалізація Lab09
Збережено архітектуру Lab01–08; додано Auth.Api, Platform.IdentityServer, Platform.Security, Payments.Api, infra/keycloak. Вибір режиму через Authentication:Mode. Матриця з методички стор. 9–10 збережена; Auth endpoints стор. 3 реалізовано. Для publish додано IsPublished та EF migration, DTO показує стан; прапорець не приховує нові ігри від попередніх лабораторних. /confirm та /approve викликають однакову операцію; PATCH status захищено orders:approve. Порти не перенумеровано.

## Діаграми (Mermaid)
```mermaid
flowchart LR
 A[Identity check] --> B[Authentication] --> C[Claims] --> D[Authorization] --> E[Allow or deny]
```
```mermaid
sequenceDiagram
 Client->>Auth: Login
 Auth-->>Client: Access JWT + HttpOnly cookie
 Client->>Auth: Refresh cookie + CSRF header
 Auth->>SQL: Lock, revoke old, insert new, commit
 Auth-->>Client: New JWT + cookie
```
```mermaid
sequenceDiagram
 Client->>Duende: authorize + challenge
 Duende->>User: Login and consent
 Duende-->>Client: Authorization code
 Client->>Duende: code + verifier
 Duende-->>Client: JWT
```
```mermaid
sequenceDiagram
 Aggregator->>IdP: Client credentials
 IdP-->>Aggregator: Access token
 Aggregator->>Orders: Bearer token
```
```mermaid
flowchart LR
 Pulumi --> Realm --> Roles --> Policies --> Scopes --> RPT --> LocalPermissionCheck
```
```mermaid
flowchart LR
 Client --> Gateway[Validate JWT] --> Service[Validate JWT independently] --> Policy[Permission and ownership] --> DB
```
