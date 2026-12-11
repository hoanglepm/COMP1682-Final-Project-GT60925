# SecurePR AI - Shift Left Security. Detect Early. Ship Secure.

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-purple.svg)](https://dotnet.microsoft.com/)
[![Angular 18](https://img.shields.io/badge/Angular-18-red.svg)](https://angular.dev/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.4+-blue.svg)](https://www.typescriptlang.org/)

AI-powered pull request security review system that detects vulnerabilities, insecure coding patterns, and misconfigurations **before code is merged**.

## Features

- **Automated Security Analysis**: Detects SQLi, XSS, SSRF, IDOR, hardcoded secrets, broken auth
- **Inline PR Comments**: Contextual feedback directly on vulnerable code lines
- **Severity Classification**: CRITICAL, HIGH, MEDIUM, LOW with OWASP Top 10 mapping
- **RAG-Enhanced**: Knowledge base retrieval for context-aware analysis
- **Real-time Processing**: Webhook-triggered instant analysis
- **Merge Gating**: Configurable severity thresholds to block risky PRs
- **Dashboard UI**: Monitor queue, view results, manage RAG knowledge base
- **Azure AD Auth**: Secured with Microsoft Identity Web (MSAL)

## Table of Contents

- [Architecture](#architecture)
- [Quick Start](#quick-start)
- [Configuration](#configuration)
- [Deployment](#deployment)
- [Team Collaboration](#team-collaboration)
- [Contributing](#contributing)
- [License](#license)

## Architecture

```
GitHub PR → Webhook → ASP.NET Core API → Queue → Security Analysis → LLM Review → PR Comments
                                              ↓
                                       RAG Retrieval (SQLite)
```

**Components**:
- **Backend**: ASP.NET Core 9 (C#) — Clean Architecture with `Core`, `Application`, `Infrastructure`, `Api` layers
- **Frontend**: Angular 18 + Angular Material — Dashboard for monitoring and management
- **Auth**: Azure AD via Microsoft Identity Web (MSAL); `SKIP_AUTH=true` bypasses auth in local dev
- **LLM**: OpenAI-compatible endpoint (Azure OpenAI or OpenAI GPT-4)
- **RAG Store**: SQLite (`rag.db`) — knowledge base for security patterns
- **Job/Repo Store**: SQLite (`jobs.db`, `repos.db`)
- **Queue**: In-process (`InProcQueue`) or Azure Service Bus
- **VCS**: GitHub integration (GitLab/Azure DevOps ready via adapter pattern)

### Backend Project Structure

```
backend-csharp/
  SecurePR.sln
  src/
    SecurePR.Core/            # Domain models, interfaces
    SecurePR.Application/     # Pipeline stages, services, queue
    SecurePR.Infrastructure/  # GitHub, OpenAI, SQLite, RAG implementations
    SecurePR.Api/             # ASP.NET Core entry point, controllers, middleware
  tests/
    SecurePR.Tests/           # xUnit test project
```

## Quick Start

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 20+](https://nodejs.org/) and npm 10+
- [Angular CLI 18](https://angular.dev/tools/cli): `npm install -g @angular/cli@18`
- OpenAI-compatible API key (OpenAI or Azure OpenAI)
- GitHub Personal Access Token

### 1. Clone Repository

```bash
git clone https://github.com/YOUR_ORG/securepr-ai-repo.git
cd securepr-ai-repo
```

### 2. Backend Setup

```bash
cd backend-csharp
dotnet restore SecurePR.sln
```

Configure environment (copy `appsettings.Development.json` values or use environment variables — see [Configuration](#configuration)).

### 3. Frontend Setup

```bash
cd frontend-angular
npm install
```

### 4. Run Application

**Backend** (port 5000, auth bypassed for local dev):
```bash
cd backend-csharp
SKIP_AUTH=true dotnet run --project src/SecurePR.Api
```

**Frontend** (port 4200):
```bash
cd frontend-angular
npm run dev
```

Access UI at: `http://localhost:4200`  
API base: `http://localhost:5000`

### 5. Run with Docker Compose

```bash
docker-compose up -d

# View logs
docker-compose logs -f

# Stop
docker-compose down
```

Services:
| Service | Host Port | Description |
|---------|-----------|-------------|
| `api` | `5000` | ASP.NET Core backend (maps to container `8080`) |
| `frontend` | `4200` | Angular dev server |

## Configuration

### Backend — `appsettings.json` / Environment Variables

Configuration lives in `backend-csharp/src/SecurePR.Api/appsettings.json`. Environment variables with uppercase property names override file values at runtime.

```jsonc
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_CLIENT_ID",
    "ClientSecret": "YOUR_CLIENT_SECRET",
    "Audience": "api://YOUR_CLIENT_ID"
  },
  "SecurePR": {
    "SecurePrIngestSecret": "change_me",
    "GitHubAllowedHosts": ["github.com"],
    "QueueProvider": "inproc",
    "LlmProvider": "openai",
    "RagEnabled": false,
    "RagDbPath": "rag.db",
    "ReposDbPath": "repos.db",
    "JobsDbPath": "jobs.db",
    "MaxInlineComments": 12,
    "MergeGateMinSeverity": "HIGH",
    "TokenEncryptionKey": "change_me",
    "StatusReportingEnabled": true,
    "StatusReportingMode": "check_run"
  }
}
```

Key environment variables:

| Variable | Description |
|----------|-------------|
| `SKIP_AUTH` | Set `true` to bypass Azure AD (local dev only) |
| `FRONTEND_URL` | CORS origin for the Angular app (default: `http://localhost:4200`) |
| `OPENAI_API_KEY` | OpenAI or Azure OpenAI key |
| `OPENAI_BASE_URL` | Base URL for OpenAI-compatible endpoint |
| `LLM_PROVIDER` | `openai` or `none` |
| `GITHUB_WEBHOOK_SECRET` | Secret for validating GitHub webhook payloads |
| `ENCRYPTION_KEY` | Base64 key for encrypting stored GitHub tokens |
| `RAG_ENABLED` | `true` to enable RAG-enhanced analysis |
| `JOBS_DB_PATH` | Path to `jobs.db` SQLite file |
| `REPOS_DB_PATH` | Path to `repos.db` SQLite file |
| `RAG_DB_PATH` | Path to `rag.db` SQLite file |

### Frontend — Azure AD (MSAL)

MSAL configuration is in `frontend-angular/src/`. Update the Azure AD `clientId`, `tenantId`, and API scope to match your app registration.

See [azure/AAD_SETUP.md](azure/AAD_SETUP.md) for full Azure AD app registration instructions.

## Deployment

### Azure Deployment

See [azure/setup.sh](azure/setup.sh) / [azure/setup.ps1](azure/setup.ps1) for automated Azure resource provisioning including:
- Azure Container Apps for the API
- Azure Static Web Apps for the Angular frontend
- Azure AD app registration
- Azure OpenAI configuration

See [azure/AAD_SETUP.md](azure/AAD_SETUP.md) for Azure AD configuration details and [azure/FREE_TIER_LIMITS.md](azure/FREE_TIER_LIMITS.md) for free-tier resource constraints.

### Docker Deployment

```bash
# Build and run all services
docker-compose up -d --build

# View logs
docker-compose logs -f api
docker-compose logs -f frontend

# Stop and remove
docker-compose down
```

The backend Dockerfile uses a multi-stage build: .NET 9 SDK for build, `aspnet:9.0-slim` for runtime. Runs as a non-root user.

## Running Tests

**Backend** (xUnit):
```bash
cd backend-csharp
dotnet test SecurePR.sln
```

**Frontend** (Karma + Jasmine):
```bash
cd frontend-angular
npm test
```

**Frontend lint**:
```bash
cd frontend-angular
npm run lint
```

## Team Collaboration

1. **Fork & Clone**:
   ```bash
   git clone https://github.com/YOUR_USERNAME/securepr-ai-repo.git
   cd securepr-ai-repo
   git remote add upstream https://github.com/YOUR_ORG/securepr-ai-repo.git
   ```

2. **Create Feature Branch**:
   ```bash
   git checkout -b feature/your-feature-name
   ```

3. **Make Changes & Verify**:
   ```bash
   # Backend build check
   cd backend-csharp && dotnet build SecurePR.sln

   # Backend tests
   cd backend-csharp && dotnet test SecurePR.sln

   # Frontend lint + tests
   cd frontend-angular && npm run lint && npm test
   ```

4. **Submit PR**:
   ```bash
   git add .
   git commit -m "feat: your feature description"
   git push origin feature/your-feature-name
   ```

## Contributing

We welcome contributions! Please follow the standard fork-and-PR workflow above.

## License

MIT.

## Support

- Email: hoang.lephanminh@vn.bosch.com | trong.lecongnguyen@vn.bosch.com | huong.nguyenthi@vn.bosch.com
- Issues: [GitHub Issues](https://github.com/YOUR_ORG/securepr-ai-repo/issues)

---

**Built with for secure software development**
