# DClutter API

.NET 9 Web API backend for the DClutter Angular app.

Data layer runs on **MySQL / TiDB** via [MySqlConnector](https://mysqlconnector.net/).

## Prerequisites

- .NET 9 SDK
- A MySQL-compatible database (MySQL 8+ or TiDB). Database name: `shiva`

## Setup

### 1. Create the schema

Apply the schema and seed data to your database (both scripts target the `shiva`
database and create it if missing — no other database is touched):

```bash
db/schema.sql   # tables
db/seed.sql     # test user + item types/variants
```

The seed creates a test login — username `testuser`, password `Test@1234`.

### 2. Configure the connection string

The connection string is read from `ConnectionStrings:DefaultConnection`.
Real credentials are kept out of git — copy the example and fill it in:

```bash
cp appsettings.Production.json.example appsettings.Production.json
```

For local development, set it via an environment variable instead:

```bash
export ConnectionStrings__DefaultConnection="Server=<host>;Port=4000;Database=shiva;User ID=<user>;Password=<pwd>;SslMode=VerifyFull;"
```

TiDB Cloud requires TLS — keep `SslMode=VerifyFull` in the connection string.

## Run

```bash
dotnet run
```

API runs on `http://localhost:5212` (see `Properties/launchSettings.json`).

## Deploy

The API is published as a self-contained `linux-arm64` build (no .NET runtime
needed on the server), managed by PM2, and reverse-proxied by nginx under
`/api/` on `shiva.dyuthitech.in`.

```bash
# build a self-contained ARM64 bundle
dotnet publish -c Release -r linux-arm64 --self-contained true -o publish

# copy publish/, appsettings.Production.json and db/tidb-ca.pem to /home/opc/dcapi
# then on the server:
pm2 start /home/opc/dcapi/ecosystem.config.js
pm2 save
```

See `deploy/ecosystem.config.js` (PM2) and `deploy/nginx-api.conf` (the nginx
`location /api/` proxy block).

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

### Lists
| Method | Route | Description |
|--------|-------|-------------|
| GET | `/api/lists/{userId}` | List the user's lists |
| GET | `/api/lists/{userId}/{listId}/items` | Items in a list |
| POST | `/api/lists` | Create a list |
| DELETE | `/api/lists/{userId}/{listId}` | Soft-delete a list |

### Activity
| Method | Route | Description |
|--------|-------|-------------|
| GET | `/api/activity/{userId}` | Recent activity log entries |

---

## Item Types Handled by POST /api/items

| ItemTypeId | Type | Extension Table |
|-----------|------|----------------|
| 1 | Activity | Tbl_ItemExt_Activity_User + sub-tables per variant |
| 2 | Task | Description field |
| 3 | Contact | Tbl_ItemExt_Resource_Contact_User + Phone + Email |
| 5 | Credentials | Tbl_ItemExt_Resource_Credential_User (varbinary) |
| 6 | Note | Tbl_ItemExt_Generic_Note_User |
| 7 | HyperLink | Tbl_ItemExt_Resource_Hyperlink_User |
| 8 | Entity | Tbl_ItemExt_Resource_Entity_User |
| 9 | Location / Address | Tbl_ItemExt_Resource_Location_User / _Address_User |

---

## Frontend Repo

https://github.com/psp8300/DCAngular
