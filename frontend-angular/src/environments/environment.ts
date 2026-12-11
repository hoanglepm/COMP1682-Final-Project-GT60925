export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5000',
  msalConfig: {
    auth: {
      clientId: 'YOUR_CLIENT_ID',
      authority: 'https://login.microsoftonline.com/YOUR_TENANT_ID',
      redirectUri: 'http://localhost:4200',
    },
  },
  apiScopes: ['api://YOUR_CLIENT_ID/access_as_user'],
};
