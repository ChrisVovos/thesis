# How to run the Item Authoring application

This guide lists the exact commands needed to run the application on a Windows machine. For the
architecture and design decisions, see the main [README](README.md).

You can run the application in one of two ways:

- **Option A — Docker** runs everything (database, API and client) with one command. Use this
  option if Docker Desktop is installed.
- **Option B — Local tools** runs the API and the client directly with .NET and Node.js. Use this
  option if SQL Server (LocalDB or Express) is installed.

All commands are for **PowerShell** and are run from the repository root (the folder that contains
`ItemAuthoring.slnx`) unless stated otherwise.

---

## About the Anthropic API key

The essay-marking feature calls Claude, so the API needs an Anthropic API key and **will not start
without one**. Create a key in the [Anthropic Console](https://console.anthropic.com/).

If you only want to evaluate the application and not the AI marking, any non-empty value works, for
example `not-used`. Everything except AI marking then works normally. Asking for an AI mark returns
a "service unavailable" message, and the essay can still be marked by hand.

---

## Option A — Docker

**Requirements:** [Docker Desktop](https://www.docker.com/products/docker-desktop/).

### 1. Create the configuration file

```powershell
Copy-Item .env.example .env
notepad .env
```

Fill in the four empty values in `.env` and save:

| Setting | What to enter |
| --- | --- |
| `MSSQL_SA_PASSWORD` | A database password with at least 8 characters, including upper case, lower case, a digit and a symbol, for example `Thesis!Db2026` |
| `JWT_SIGNING_KEY` | A random value of at least 64 characters (see the command below) |
| `SEED_ADMIN_PASSWORD` | The administrator password you will sign in with. It needs at least 12 characters, including upper case, lower case, a digit and a symbol, for example `Admin!Thesis2026` |
| `ANTHROPIC_API_KEY` | Your Anthropic key, or `not-used` |

To generate a signing key, run this command and paste its output into `.env`:

```powershell
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

### 2. Start the application

```powershell
docker compose up --build
```

The first start downloads the images, builds the API and client, creates the database and generates
2,000 sample items, so it takes several minutes. It is ready when the log stops scrolling and shows
`Application started`.

### 3. Open the application

| What | Address |
| --- | --- |
| **Application** | http://localhost:8080 |
| Swagger (REST API documentation) | http://localhost:5080/swagger |
| GraphQL | http://localhost:5080/graphql |

Sign in as **`administrator@itemauthoring.local`** with the `SEED_ADMIN_PASSWORD` from `.env`.

To stop, press `Ctrl+C`, then run:

```powershell
docker compose down
```

---

## Option B — Local tools

**Requirements:**

| Tool | Version | Check with |
| --- | --- | --- |
| .NET SDK | 10.0 or later | `dotnet --version` |
| Node.js | 20.19+, 22.12+ or 24.x | `node --version` |
| SQL Server | LocalDB, Express, or any 2022/2025 edition | `sqllocaldb info` (LocalDB) or `Get-Service MSSQL*` |

### 1. Create the secrets (once)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\init-dev-secrets.ps1 -AnthropicApiKey 'YOUR-ANTHROPIC-KEY'
```

Replace `YOUR-ANTHROPIC-KEY` with your key, or with `not-used`.

The script prints the **administrator password once. Write it down.** The secrets are stored in your
Windows user profile, not in the repository.

### 2. Start the API (terminal 1)

**If you use LocalDB**, which is the default:

```powershell
dotnet run --project src/ItemAuthoring.Api
```

**If you use SQL Server Express** instead, set the connection string first in the same terminal:

```powershell
$env:ConnectionStrings__ItemAuthoringDatabase = 'Server=.\SQLEXPRESS;Database=ItemAuthoring;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run --project src/ItemAuthoring.Api
```

On the first start, the API creates the database and fills it with roles, the administrator account
and sample items. It is ready when it shows `Now listening on: http://localhost:5110`. Leave this
terminal open.

### 3. Start the client (terminal 2)

Open a **second** PowerShell window in the repository root:

```powershell
cd client
npm install
npm start
```

`npm install` is needed only the first time. The client is ready when it shows
`Local: http://localhost:4200/`.

### 4. Open the application

| What | Address |
| --- | --- |
| **Application** | http://localhost:4200 |
| Swagger (REST API documentation) | http://localhost:5110/swagger |
| GraphQL | http://localhost:5110/graphql |
| Health check | http://localhost:5110/health |

Sign in as **`administrator@itemauthoring.local`** with the password printed in step 1.

To stop, press `Ctrl+C` in both terminals.

---

## Running the tests (optional)

```powershell
dotnet test ItemAuthoring.slnx
```

```powershell
cd client
npm run test:ci
```

The integration tests need Docker. Without Docker they are reported as **skipped**, not failed.

---

## Troubleshooting

| Problem | Cause and fix |
| --- | --- |
| `The ApiKey field is required` | The Anthropic key is missing. Run step 1 again with `-AnthropicApiKey`, or set `ANTHROPIC_API_KEY` in `.env` for Docker. |
| `Unable to locate a Local Database Runtime installation` | LocalDB is not installed. Use the SQL Server Express command in step 2, or Option A. |
| `address already in use` | Another program is using port 5110, 4200 or 8080. Close it and try again. |
| `running scripts is disabled on this system` | Run the script with `powershell -ExecutionPolicy Bypass -File ...` as shown in step 1. |
| The sign-in page says the credentials are wrong | Use the password printed by the secrets script (Option B) or the `SEED_ADMIN_PASSWORD` from `.env` (Option A). The account is created only once, on the first start, with the password configured at that time. |
| A warning that the ASP.NET Core developer certificate is not trusted | This is harmless; the default profile uses HTTP. |
