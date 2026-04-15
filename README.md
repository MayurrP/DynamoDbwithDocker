# RegionpocApi — CRUD with Local DynamoDB (Docker)

A .NET 8 Web API that performs **Create, Read, Update, Delete (CRUD)** operations on a `Regions` table
using **Amazon DynamoDB running locally in Docker** — no AWS account required.

---

## Table of Contents

1. [Project Structure](#1-project-structure)
2. [Prerequisites](#2-prerequisites)
3. [How It Works](#3-how-it-works)
4. [DynamoDB Integration & Repository Pattern](#4-dynamodb-integration--repository-pattern)
5. [Option A — Run Everything with Docker Compose](#5-option-a--run-everything-with-docker-compose)
6. [Option B — Run DynamoDB in Docker, API in Visual Studio](#6-option-b--run-dynamodb-in-docker-api-in-visual-studio)
7. [API Endpoints](#7-api-endpoints)
8. [Sample Requests](#8-sample-requests)
9. [Useful Docker Commands](#9-useful-docker-commands)
10. [View Tables and Data in Docker](#10-view-tables-and-data-in-docker)
11. [Troubleshooting](#11-troubleshooting)

---

## 1. Project Structure

```
RegionService/
??? docker-compose.yml                      ? Starts DynamoDB + API together
??? RegionpocApi/
    ??? Dockerfile                          ? Builds & runs the .NET 8 API in a container
    ??? appsettings.json                    ? DynamoDB + AWS credentials config
    ??? Program.cs                          ? App entry point — bootstrap wiring only
    ??? Models/
    ?   ??? Region.cs                       ? Region data model
    ??? Settings/
    ?   ??? DynamoDbSettings.cs             ? Typed config (UseLocal, ServiceUrl, TableName)
    ?   ??? AwsSettings.cs                  ? AWS credentials config (Region, AccessKey, SecretKey)
    ??? Repositories/
    ?   ??? IRegionRepository.cs            ? CRUD contract (repository pattern)
    ?   ??? RegionRepository.cs             ? DynamoDB CRUD implementation
    ??? Infrastructure/
    ?   ??? DynamoDbServiceExtensions.cs    ? DI registration — client + repository wiring
    ?   ??? DynamoDbInitializer.cs          ? Auto-creates table on startup with retry backoff
    ??? Controllers/
        ??? RegionsController.cs            ? REST API endpoints
```

---

## 2. Prerequisites

Install the following tools before proceeding:

| Tool | Version | Download |
|------|---------|----------|
| .NET SDK | 8.0+ | https://dotnet.microsoft.com/download |
| Docker Desktop | Latest | https://www.docker.com/products/docker-desktop |

Verify installations:

```powershell
dotnet --version
# Expected: 8.x.x

docker --version
# Expected: Docker version 24.x.x or higher

docker compose version
# Expected: Docker Compose version v2.x.x
```

---

## 3. How It Works

```
???????????????????????????????????
?         Docker Network          ?
?                                 ?
?  ???????????????????????????    ?
?  ?   regionpocapi          ?    ?
?  ?   .NET 8 API            ?    ?
?  ?   localhost:5000        ?    ?
?  ???????????????????????????    ?
?               ? HTTP:8000       ?
?  ???????????????????????????    ?
?  ?   dynamodb-local        ?    ?
?  ?   amazon/dynamodb-local ?    ?
?  ?   localhost:8000        ?    ?
?  ???????????????????????????    ?
???????????????????????????????????
```

- **DynamoDB Local** runs inside Docker on port `8000`.
- The **API** connects to DynamoDB using `http://dynamodb-local:8000` (Docker service name) or `http://localhost:8000` (when running outside Docker).
- The `Regions` table is **automatically created** when the API starts if it does not exist, with **retry and exponential backoff** (up to 5 attempts).
- When `DynamoDb:UseLocal=true` — dummy credentials (`local` / `local`) are used; local DynamoDB does not validate them.
- When `DynamoDb:UseLocal=false` — real AWS credentials from the `AWS` section in `appsettings.json` are used.
- Data is stored **in-memory** and resets when the Docker container restarts.

---

## 4. DynamoDB Integration & Repository Pattern

All DynamoDB wiring is cleanly separated from `Program.cs` into dedicated files.

### Architecture

```
Program.cs
  ?? builder.Services.AddDynamoDb(...)           ? one call, defined in DynamoDbServiceExtensions.cs
  ?? DynamoDbInitializer.EnsureTableExistsAsync  ? one call, defined in DynamoDbInitializer.cs

Infrastructure/DynamoDbServiceExtensions.cs
  ?? Registers IAmazonDynamoDB singleton         ? local Docker or real AWS, based on UseLocal flag
  ?? Registers IRegionRepository ? RegionRepository  ? repository pattern DI wiring

Infrastructure/DynamoDbInitializer.cs
  ?? Creates Regions table if missing            ? retries up to 5 times with exponential backoff
```

### Configuration — `appsettings.json`

```json
{
  "AWS": {
    "Region": "ap-south-1",
    "AccessKey": "YOUR_ACCESS_KEY",
    "SecretKey": "YOUR_SECRET_KEY"
  },
  "DynamoDb": {
    "UseLocal": true,
    "ServiceUrl": "http://localhost:8000",
    "TableName": "Regions"
  }
}
```

| Setting | Purpose |
|---|---|
| `DynamoDb:UseLocal` | `true` ? local Docker DynamoDB; `false` ? real AWS DynamoDB |
| `DynamoDb:ServiceUrl` | Docker DynamoDB endpoint — used only when `UseLocal=true` |
| `DynamoDb:TableName` | DynamoDB table name to create/use |
| `AWS:Region` | AWS region — used only when `UseLocal=false` |
| `AWS:AccessKey` | IAM access key — used only when `UseLocal=false` |
| `AWS:SecretKey` | IAM secret key — used only when `UseLocal=false` |

> **Note:** Never commit real `AccessKey`/`SecretKey` values to source control.
> Use environment variables, `appsettings.Development.json` (git-ignored), or a secrets manager for production.

### Settings Models

**`Settings/DynamoDbSettings.cs`** — binds the `DynamoDb` config section:
```csharp
public class DynamoDbSettings
{
    public bool   UseLocal   { get; set; } = true;
    public string ServiceUrl { get; set; } = string.Empty;
    public string TableName  { get; set; } = string.Empty;
}
```

**`Settings/AwsSettings.cs`** — binds the `AWS` config section:
```csharp
public class AwsSettings
{
    public string Region    { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}
```

### DI Registration — `DynamoDbServiceExtensions.cs`

Registers both the DynamoDB client and the repository in one extension method call:

```csharp
// Program.cs
builder.Services.AddDynamoDb(dynamoDbSettings, awsSettings);
```

Internally it branches on `UseLocal`:

```
UseLocal=true  ? BasicAWSCredentials("local","local") + ServiceURL  (Docker container)
UseLocal=false ? BasicAWSCredentials(AccessKey, SecretKey) + RegionEndpoint  (real AWS)
```

### Repository Pattern

| File | Role |
|---|---|
| `IRegionRepository` | Defines the CRUD contract — `GetAllAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync` |
| `RegionRepository` | Implements the contract using DynamoDB SDK — `ScanAsync`, `GetItemAsync`, `PutItemAsync`, `DeleteItemAsync` |
| `RegionsController` | Injects `IRegionRepository` — has no knowledge of DynamoDB internals |

### Startup Table Creation — `DynamoDbInitializer.cs`

On every startup, the initializer checks whether the `Regions` table exists and creates it if missing.
If DynamoDB is not yet ready (e.g., Docker container still starting), it retries with exponential backoff:

```
Attempt 1 ? wait  500ms
Attempt 2 ? wait 1000ms
Attempt 3 ? wait 2000ms
Attempt 4 ? wait 4000ms
Attempt 5 ? throw (startup fails with clear error in logs)
```

---

## 5. Option A — Run Everything with Docker Compose

This is the **recommended approach**. Both DynamoDB and the API run in Docker.

### Step 1 — Navigate to the solution root

```powershell
cd C:\repos\Practice\RegionService
```

### Step 2 — Build and start all containers

```powershell
docker compose up --build
```

> `--build` forces Docker to rebuild the API image. You can omit it on subsequent runs if code has not changed.

### Step 3 — Verify containers are running

```powershell
docker compose ps
```

Expected output:

```
NAME              IMAGE                        STATUS          PORTS
dynamodb-local    amazon/dynamodb-local        Up              0.0.0.0:8000->8000/tcp
regionpocapi      regionservice-regionpocapi   Up              0.0.0.0:5000->8080/tcp
```

### Step 4 — Open Swagger UI

```
http://localhost:5000/swagger
```

### Step 5 — Stop all containers

```powershell
docker compose down
```

---

## 6. Option B — Run DynamoDB in Docker, API in Visual Studio

Use this option when you want to **debug the API** in Visual Studio while DynamoDB runs in Docker.

### Step 1 — Start only the DynamoDB container

```powershell
docker run -d `
  --name dynamodb-local `
  -p 8000:8000 `
  amazon/dynamodb-local `
  -jar DynamoDBLocal.jar -sharedDb -inMemory
```

### Step 2 — Verify DynamoDB is running

```powershell
docker ps
```

You should see `dynamodb-local` with port `0.0.0.0:8000->8000/tcp`.

### Step 3 — Run the API

Open the solution in **Visual Studio** and press **F5**, or run from the terminal:

```powershell
cd C:\repos\Practice\RegionService\RegionpocApi
dotnet run
```

### Step 4 — Open Swagger UI

```
https://localhost:{port}/swagger
```

> The port is shown in the terminal output after `dotnet run`, e.g. `Now listening on: https://localhost:7001`.

### Step 5 — Stop the DynamoDB container

```powershell
docker stop dynamodb-local
docker rm dynamodb-local
```

---

## 7. API Endpoints

Base URL (Docker Compose): `http://localhost:5000/api/regions`
Base URL (Visual Studio):   `https://localhost:{port}/api/regions`

| Method   | Endpoint              | Description              | Success Code |
|----------|-----------------------|--------------------------|--------------|
| `GET`    | `/api/regions`        | Get all regions          | `200 OK`     |
| `GET`    | `/api/regions/{id}`   | Get region by ID         | `200 OK`     |
| `POST`   | `/api/regions`        | Create a new region      | `201 Created`|
| `PUT`    | `/api/regions/{id}`   | Update an existing region| `200 OK`     |
| `DELETE` | `/api/regions/{id}`   | Delete a region          | `204 No Content` |

---

## 8. Sample Requests

You can test using **Swagger UI**, **curl**, or any REST client (Postman, Bruno, etc.).

### Create a Region (POST)

```powershell
curl -X POST http://localhost:5000/api/regions `
  -H "Content-Type: application/json" `
  -d '{
    "regionId": "R001",
    "regionName": "North America",
    "country": "USA",
    "isActive": true
  }'
```

### Get All Regions (GET)

```powershell
curl http://localhost:5000/api/regions
```

### Get Region by ID (GET)

```powershell
curl http://localhost:5000/api/regions/R001
```

### Update a Region (PUT)

```powershell
curl -X PUT http://localhost:5000/api/regions/R001 `
  -H "Content-Type: application/json" `
  -d '{
    "regionId": "R001",
    "regionName": "North America Updated",
    "country": "USA",
    "isActive": false
  }'
```

### Delete a Region (DELETE)

```powershell
curl -X DELETE http://localhost:5000/api/regions/R001
```

---

## 9. Useful Docker Commands

### View running containers

```powershell
docker ps
```

### View logs of a specific container

```powershell
# API logs
docker logs regionpocapi

# DynamoDB logs
docker logs dynamodb-local
```

### Follow live logs

```powershell
docker logs -f regionpocapi
```

### List DynamoDB tables (verify table was created)

```powershell
aws dynamodb list-tables `
  --endpoint-url http://localhost:8000 `
  --region us-east-1 `
  --no-sign-request
```

> This requires the AWS CLI installed. If you don't have it, use Swagger UI or curl to verify the API works.

### Scan all items in the Regions table

```powershell
aws dynamodb scan `
  --table-name Regions `
  --endpoint-url http://localhost:8000 `
  --region us-east-1 `
  --no-sign-request
```

### Rebuild only the API image

```powershell
cd C:\repos\Practice\RegionService
docker compose build regionpocapi
```

### Restart only the API container (without stopping DynamoDB)

```powershell
docker compose restart regionpocapi
```

### Remove all containers and images created by compose

```powershell
docker compose down --rmi all
```

---

## 10. View Tables and Data in Docker

There are **3 ways** to inspect your DynamoDB tables and data while containers are running.

---

### Option 1 — DynamoDB Admin UI ? Recommended (Visual Browser)

A web-based UI like a mini database explorer. Already added to `docker-compose.yml`.

#### Step 1 — Start all containers

```powershell
cd C:\repos\Practice\RegionService
docker compose up --build
```

#### Step 2 — Open the Admin UI in browser

```
http://localhost:8001
```

You will see:

```
????????????????????????????????????????????
?          DynamoDB Admin UI               ?
?                                          ?
?  Tables                                  ?
?  ? Regions                        [View] ?
?                                          ?
?  Items in Regions:                       ?
?  RegionId ? RegionName    ? Country      ?
?  R001     ? North America ? USA          ?
?  R002     ? Europe        ? Germany      ?
????????????????????????????????????????????
```

You can **browse**, **create**, **edit**, and **delete** items directly from the UI.

---

### Option 2 — AWS CLI Commands (Terminal)

Requires **AWS CLI** installed on your machine. Download: https://aws.amazon.com/cli/

#### List all tables

```powershell
aws dynamodb list-tables `
  --endpoint-url http://localhost:8000 `
  --region us-east-1 `
  --no-sign-request
```

Expected output:

```json
{ "TableNames": [ "Regions" ] }
```

#### Scan — see ALL data in the table

```powershell
aws dynamodb scan `
  --table-name Regions `
  --endpoint-url http://localhost:8000 `
  --region us-east-1 `
  --no-sign-request
```

Expected output:

```json
{
  "Items": [
    {
      "RegionId":   { "S": "R001" },
      "RegionName": { "S": "North America" },
      "Country":    { "S": "USA" },
      "IsActive":   { "BOOL": true }
    }
  ],
  "Count": 1
}
```

#### Get a single item by RegionId

```powershell
aws dynamodb get-item `
  --table-name Regions `
  --key '{"RegionId": {"S": "R001"}}' `
  --endpoint-url http://localhost:8000 `
  --region us-east-1 `
  --no-sign-request
```

#### Describe table structure (key schema, billing mode, etc.)

```powershell
aws dynamodb describe-table `
  --table-name Regions `
  --endpoint-url http://localhost:8000 `
  --region us-east-1 `
  --no-sign-request
```

---

### Option 3 — Swagger UI (Built-In, No Extra Tools)

Your API already exposes Swagger. While containers are running, open:

```
http://localhost:5000/swagger
```

Use **GET /api/regions** to see all items, or **GET /api/regions/{id}** to fetch one item.

---

### Summary Table

| Option | URL / Tool | Best For |
|--------|-----------|----------|
| **DynamoDB Admin UI** | `http://localhost:8001` | Visual browsing, edit items in UI |
| **AWS CLI** | Terminal commands | Quick checks, scripting |
| **Swagger UI** | `http://localhost:5000/swagger` | Testing API + viewing responses |

---

## 11. Troubleshooting

### ? Port 8000 already in use

```
Error: Bind for 0.0.0.0:8000 failed: port is already allocated
```

**Fix:** Stop the process using port 8000:

```powershell
# Find what is using port 8000
netstat -ano | findstr :8000

# Kill the process (replace <PID> with the actual PID)
taskkill /PID <PID> /F
```

---

### ? API cannot connect to DynamoDB

**Symptom:** API starts but all requests fail with a connection error.

**Fix:** Make sure DynamoDB container is running:

```powershell
docker ps
```

If running **outside Docker Compose**, confirm `appsettings.json` has:

```json
"DynamoDb": {
  "ServiceUrl": "http://localhost:8000",
  "TableName": "Regions"
}
```

If running **inside Docker Compose**, the `DynamoDb__ServiceUrl` environment variable in `docker-compose.yml` overrides it automatically:

```yaml
- DynamoDb__ServiceUrl=http://dynamodb-local:8000
```

---

### ? Table not found error

The `DynamoDbInitializer` auto-creates the table on startup. If it fails:

1. Check API logs: `docker logs regionpocapi`
2. Ensure the DynamoDB container started before the API: `docker compose ps`
3. Restart the API: `docker compose restart regionpocapi`

---

### ? Docker Desktop not running

```
Error: Cannot connect to the Docker daemon
```

**Fix:** Open **Docker Desktop** from the Start menu and wait for it to fully start before running any `docker` commands.
