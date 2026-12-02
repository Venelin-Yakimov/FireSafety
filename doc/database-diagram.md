# Диаграма на таблиците

Базата съдържа шест основни таблици. `SpecialistFireServiceTypes` свързва специалистите с видовете услуги. Изгледите `vw_OpenSafetyRequests` и `vw_FireSpecialistProfiles` не са таблици и затова не са включени.

```mermaid
erDiagram
    Users ||--o{ SafetyRequests : "ClientId"
    FireServiceTypes ||--o{ SafetyRequests : "FireServiceTypeId"
    Users ||--o{ SpecialistFireServiceTypes : "SpecialistId"
    FireServiceTypes ||--o{ SpecialistFireServiceTypes : "FireServiceTypeId"
    SafetyRequests ||--o{ Offers : "SafetyRequestId"
    Users ||--o{ Offers : "FireSpecialistId"
    SafetyRequests ||--o| Reviews : "SafetyRequestId"

    Users {
        int UserId PK
        string Email UK
        string PasswordHash
        string FullName
        string Phone
        string Role
        boolean IsBlocked
        datetime CreatedAt
    }
    FireServiceTypes {
        int FireServiceTypeId PK
        string Name UK
        boolean IsActive
    }
    SpecialistFireServiceTypes {
        int SpecialistId PK, FK
        int FireServiceTypeId PK, FK
    }
    SafetyRequests {
        int SafetyRequestId PK
        int ClientId FK
        int FireServiceTypeId FK
        string Title
        string Description
        string ExactAddress
        string Status
        datetime CreatedAt
    }
    Offers {
        int OfferId PK
        int SafetyRequestId FK
        int FireSpecialistId FK
        decimal Price
        string Message
        string Status
        datetime CreatedAt
    }
    Reviews {
        int ReviewId PK
        int SafetyRequestId FK, UK
        tinyint Rating
        string Comment
        datetime CreatedAt
    }
```
