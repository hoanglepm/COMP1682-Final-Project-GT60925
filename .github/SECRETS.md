# GitHub Actions Secrets Reference

Add these in **Settings → Secrets and variables → Actions** of your GitHub repository.

| Secret | Required by | Where to get it |
|--------|-------------|-----------------|
| `AZURE_WEBAPP_PUBLISH_PROFILE` | backend-deploy.yml | Azure Portal → App Service `securepr-api` → **Get publish profile** (download XML) |
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | frontend-deploy.yml | Azure Portal → Static Web App `securepr-ui` → **Manage deployment token** |
| `API_BASE_URL` | frontend-deploy.yml | `https://securepr-api.azurewebsites.net` |
| `AZURE_TENANT_ID` | azure/setup.sh | Azure Portal → Entra ID → Overview → Tenant ID |
| `AZURE_CLIENT_ID` | azure/setup.sh | Azure Portal → Entra ID → App registrations → SecurePR AI → Application (client) ID |
| `AZURE_CLIENT_SECRET` | azure/setup.sh | Azure Portal → Entra ID → App registrations → Certificates & secrets → New client secret |
| `OPENAI_API_KEY` | Backend runtime | OpenAI dashboard or Azure OpenAI resource key |
| `GITHUB_WEBHOOK_SECRET` | Backend runtime | Any random 32+ char string; set same value in GitHub webhook settings |
| `ENCRYPTION_KEY` | Backend runtime | Random 32-byte base64 string: `openssl rand -base64 32` |

## Notes
- `GITHUB_TOKEN` is automatically provided by GitHub Actions — no manual setup needed.
- Never commit secret values to source control. Use this file for reference only.
- Rotate secrets if accidentally exposed; update both Azure App Service settings and GitHub secrets.
