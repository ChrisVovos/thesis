# Item Authoring — Angular client

The Angular 20 client of the item authoring platform. It has one feature set and can switch between
two transports, REST and GraphQL, at runtime. The architecture, the backend and the full setup are
described in the [repository README](../README.md). For copy-and-paste run instructions, see
[howtoRunReadme.md](../howtoRunReadme.md).

## Prerequisites

- Node.js 20.19+, 22.12+ or 24.x
- The API running on `http://localhost:5110` (`dotnet run --project src/ItemAuthoring.Api` from the
  repository root)

## Development server

```powershell
npm install
npm start
```

Open `http://localhost:4200`. `npm start` runs `ng serve` with `proxy.conf.json`, which forwards
`/api`, `/graphql` and `/health` to the API on `http://localhost:5110`, so the browser sees a single
origin. The application reloads whenever a source file changes.

Sign in as `administrator@itemauthoring.local` with the password printed by
`scripts/init-dev-secrets.ps1`.

## Commands

| Command | Purpose |
| --- | --- |
| `npm start` | Dev server with the API proxy |
| `npm run build` | Production build into `dist/` (AOT, budgets enforced) |
| `npm run watch` | Development build in watch mode |
| `npm test` | Jest unit and component tests in watch mode |
| `npm run test:ci` | Jest single run with coverage |
| `npm run lint` | ESLint with `angular-eslint` |
| `npm run e2e:install` | Install the Playwright browser (once) |
| `npm run e2e` | Playwright end-to-end suite, run over both transports |
| `npm run codegen` | Regenerate the typed REST client and GraphQL operations from `../artifacts` |

`npm run codegen` reads `../artifacts/openapi.json` and `../artifacts/schema.graphql`. Produce them
with `../scripts/export-contracts.ps1`.

## Structure

```
src/app/core/          guards, interceptors, auth, transport selection, error normalization
src/app/features/      items, exams, launch, administration, auth — lazy loaded standalone routes
src/app/shared/        reusable components (status chip, load state, transport selector) and models
src/app/data-access/
  gateways/            the transport-agnostic contracts
  rest/                HttpClient implementations
  graphql/             Apollo implementations
e2e/                   Playwright specs
```
