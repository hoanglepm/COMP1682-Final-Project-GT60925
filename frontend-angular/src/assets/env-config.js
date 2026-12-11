// Runtime environment injection for Azure Static Web Apps.
// Azure replaces placeholder values at deploy time via app settings.
// In local dev this file is served as-is from ng serve.
(function (window) {
  window.__env = window.__env || {};
  window.__env.apiBaseUrl = 'http://localhost:5000';
  window.__env.msalClientId = 'YOUR_CLIENT_ID';
  window.__env.msalTenantId = 'YOUR_TENANT_ID';
  window.__env.msalRedirectUri = window.location.origin;
  window.__env.apiScope = 'api://YOUR_CLIENT_ID/access_as_user';
})(window);
