# Azure AD / Entra ID App Registration Setup

One app registration covers both the backend API and the Angular SPA.

## Step 1 — Create the registration

1. Go to **Azure Portal → Entra ID → App registrations → New registration**
2. Name: `SecurePR AI`
3. Supported account types: **Single tenant** (or multi-tenant if needed)
4. Redirect URI: leave blank for now → **Register**

## Step 2 — Note tenant and client IDs

From the **Overview** page copy:
- **Application (client) ID** → used as `ClientId` / `YOUR_CLIENT_ID`
- **Directory (tenant) ID** → used as `TenantId` / `YOUR_TENANT_ID`

## Step 3 — Expose an API scope

1. Left menu → **Expose an API**
2. **Set Application ID URI** → accept default `api://<client-id>`
3. **Add a scope**:
   - Scope name: `access_as_user`
   - Who can consent: Admins and users
   - Display name: `Access SecurePR API`
   - Description: `Allows the Angular SPA to call the SecurePR backend on behalf of the user`
   - State: Enabled
4. Save

## Step 4 — Add SPA redirect URIs

1. Left menu → **Authentication → Add a platform → Single-page application**
2. Add redirect URIs:
   - `http://localhost:4200` (local dev)
   - `https://<your-static-web-app>.azurestaticapps.net` (production)
3. Enable **Access tokens** and **ID tokens** under implicit grant (needed for MSAL redirect flow)
4. Save

## Step 5 — API permissions

1. Left menu → **API permissions → Add a permission → Microsoft Graph → Delegated**
2. Add: `User.Read`
3. Click **Grant admin consent** (if you have admin rights)

## Step 6 — Client secret (for backend)

1. Left menu → **Certificates & secrets → New client secret**
2. Description: `securepr-api-secret`, Expires: 24 months
3. Copy the **Value** immediately (shown once)
4. Store as:
   - Azure App Service env var: `AzureAd__ClientSecret`
   - GitHub secret: `AZURE_CLIENT_SECRET`

## Step 7 — Update configuration

**Backend** (`appsettings.json` or Azure App Service settings):
```
AzureAd__TenantId    = <Directory (tenant) ID>
AzureAd__ClientId    = <Application (client) ID>
AzureAd__ClientSecret = <secret value from step 6>
AzureAd__Audience    = api://<Application (client) ID>
```

**Frontend** (`environment.ts` / `environment.prod.ts`):
```typescript
msalConfig: {
  auth: {
    clientId: '<Application (client) ID>',
    authority: 'https://login.microsoftonline.com/<Directory (tenant) ID>',
    redirectUri: 'https://<your-static-web-app>.azurestaticapps.net'
  }
},
apiScopes: ['api://<Application (client) ID>/access_as_user']
```

## Step 8 — Verify SSO flow

1. Open the Angular app → browser redirects to Microsoft login
2. Sign in with an account in the tenant
3. Consent to `Access SecurePR API` scope
4. App loads; check network tab for `Authorization: Bearer ...` header on API calls
5. Backend returns `200` on protected routes; `401` without token
