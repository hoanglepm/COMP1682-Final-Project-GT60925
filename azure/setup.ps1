# azure/setup.ps1 — Provision SecurePR AI on Azure Free Tier (PowerShell)
# Prerequisites: Azure CLI installed, logged in (az login)
# Usage: .\azure\setup.ps1
# Required env vars: AZURE_TENANT_ID, AZURE_CLIENT_ID, AZURE_CLIENT_SECRET,
#                    OPENAI_API_KEY, GITHUB_WEBHOOK_SECRET, ENCRYPTION_KEY

param(
    [string]$ResourceGroup = "securepr-rg",
    [string]$Location      = "eastus",
    [string]$PlanName      = "securepr-plan",
    [string]$ApiAppName    = "securepr-api",
    [string]$SwaName       = "securepr-ui"
)

$ErrorActionPreference = "Stop"

$tenantId     = $env:AZURE_TENANT_ID     ?? (Read-Host "AZURE_TENANT_ID")
$clientId     = $env:AZURE_CLIENT_ID     ?? (Read-Host "AZURE_CLIENT_ID")
$clientSecret = $env:AZURE_CLIENT_SECRET ?? (Read-Host "AZURE_CLIENT_SECRET")
$webhookSecret = $env:GITHUB_WEBHOOK_SECRET ?? (Read-Host "GITHUB_WEBHOOK_SECRET")
$encKey       = $env:ENCRYPTION_KEY      ?? (Read-Host "ENCRYPTION_KEY")
$openaiKey    = $env:OPENAI_API_KEY      ?? ""

Write-Host "==> Creating resource group: $ResourceGroup in $Location"
az group create --name $ResourceGroup --location $Location --output none

Write-Host "==> Creating App Service plan (Free F1, Linux)"
az appservice plan create `
    --name $PlanName `
    --resource-group $ResourceGroup `
    --sku FREE `
    --is-linux `
    --output none

Write-Host "==> Creating Web App for C# backend (.NET 9)"
az webapp create `
    --name $ApiAppName `
    --resource-group $ResourceGroup `
    --plan $PlanName `
    --runtime "DOTNETCORE:9.0" `
    --output none

Write-Host "==> Creating Azure Static Web App for Angular frontend"
$swaOutput = az staticwebapp create `
    --name $SwaName `
    --resource-group $ResourceGroup `
    --location $Location `
    --output json | ConvertFrom-Json

$frontendUrl = "https://$($swaOutput.defaultHostname)"
Write-Host "    Frontend URL: $frontendUrl"

Write-Host "==> Configuring backend App Service settings"
az webapp config appsettings set `
    --name $ApiAppName `
    --resource-group $ResourceGroup `
    --settings `
        "AzureAd__Instance=https://login.microsoftonline.com/" `
        "AzureAd__TenantId=$tenantId" `
        "AzureAd__ClientId=$clientId" `
        "AzureAd__ClientSecret=$clientSecret" `
        "AzureAd__Audience=api://$clientId" `
        "FRONTEND_URL=$frontendUrl" `
        "OPENAI_API_KEY=$openaiKey" `
        "GITHUB_WEBHOOK_SECRET=$webhookSecret" `
        "ENCRYPTION_KEY=$encKey" `
        "JOBS_DB_PATH=/home/data/jobs.db" `
        "REPOS_DB_PATH=/home/data/repos.db" `
        "RAG_DB_PATH=/home/data/rag.db" `
    --output none

$backendUrl = "https://$ApiAppName.azurewebsites.net"

Write-Host ""
Write-Host "=== Provisioning complete ===" -ForegroundColor Green
Write-Host "  Backend:  $backendUrl"
Write-Host "  Frontend: $frontendUrl"
Write-Host ""
Write-Host "Next steps:"
Write-Host "  1. Complete Azure AD setup: see azure/AAD_SETUP.md"
Write-Host "  2. Download publish profile -> GitHub secret AZURE_WEBAPP_PUBLISH_PROFILE"
Write-Host "  3. Get SWA token -> GitHub secret AZURE_STATIC_WEB_APPS_API_TOKEN"
Write-Host "  4. Update frontend/src/environments with real ClientId/TenantId/redirectUri"
Write-Host "  5. Push to main -> GitHub Actions auto-deploys"
