# DClutter API

.NET 9 Web API backend for the DClutter Angular app.

## Prerequisites

- .NET 9 SDK
- SQL Server (local or Express) with Windows Authentication
- Database: `DClutter_Angular`

## Setup

Update `appsettings.json` with your SQL Server instance:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_INSTANCE;Database=DClutter_Angular;Trusted_Connection=True;TrustServerCertificate=True"
}
```

## Run

```bash
dotnet run
```

API runs on `http://localhost:5000`

---

## Endpoints

### Auth
| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/auth/login` | Login with username + password |

### Items
| Method | Route | Description |
|--------|-------|-------------|
| GET | `/api/items/{userId}` | List items (search, typeId, page, pageSize) |
| POST | `/api/items` | Create any item type |
| GET | `/api/items/{userId}/types` | Item type counts for filter chips |
| GET | `/api/items/{userId}/variants` | All variants (for create dialogs) |
| GET | `/api/items/{userId}/contacts` | Contact list (for activity linking) |
| GET | `/api/items/{userId}/phones/{contactItemId}` | Phones for a contact |

---

## Item Types Handled by POST /api/items

| ItemTypeId | Type | Extension Table |
|-----------|------|----------------|
| 1 | Activity | Tbl_ItemExt_Activity_User + sub-tables per variant |
| 2 | Task | Description field |
| 3 | Contact | Tbl_ItemExt_Resource_Contact_User + Phone + Email |
| 4 | Document | Description field |
| 5 | Credentials | Tbl_ItemExt_Resource_Credential_User (varbinary) |
| 6 | Note | Tbl_ItemExt_Generic_Note_User |
| 7 | HyperLink | Tbl_ItemExt_Resource_Hyperlink_User |
| 8 | Entity | Tbl_ItemExt_Resource_Entity_User |
| 9 | Location / Address | Tbl_ItemExt_Resource_Location_User / _Address_User |
| 10 | Knowledge | Description field |
| 12 | Money | Description field |

---

## Frontend Repo

https://github.com/psp8300/DCAngular
