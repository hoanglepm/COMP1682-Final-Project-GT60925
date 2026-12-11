export const environment = {
  production: true,
  apiBaseUrl: (window as any).__ENV__?.API_BASE_URL || '/api',
  msalConfig: {
    auth: {
      clientId: (window as any).__ENV__?.MSAL_CLIENT_ID || 'YOUR_CLIENT_ID',
      authority: `https://login.microsoftonline.com/${(window as any).__ENV__?.MSAL_TENANT_ID || 'YOUR_TENANT_ID'}`,
      redirectUri: window.location.origin,
    },
  },
  apiScopes: [`api://${(window as any).__ENV__?.MSAL_CLIENT_ID || 'YOUR_CLIENT_ID'}/access_as_user`],
};
