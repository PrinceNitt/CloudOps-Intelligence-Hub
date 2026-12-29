export interface AuthConfig {
  clientId: string;
  authority: string;
  redirectUri: string;
  apiScope: string;
}

export interface AppConfig {
  apiBaseUrl: string;
  auth: AuthConfig | null;
}

export type ConfigResult =
  | { ok: true; config: AppConfig }
  | { ok: false; errors: string[] };

export interface RawEnv {
  VITE_API_BASE_URL?: string;
  VITE_AUTH_ENABLED?: string;
  VITE_ENTRA_CLIENT_ID?: string;
  VITE_ENTRA_TENANT_ID?: string;
  VITE_ENTRA_INSTANCE?: string;
  VITE_ENTRA_REDIRECT_URI?: string;
  VITE_ENTRA_API_SCOPE?: string;
}

const DEFAULT_INSTANCE = 'https://login.microsoftonline.com';
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function value(raw: string | undefined): string {
  return (raw ?? '').trim();
}

function parseUrl(raw: string): URL | null {
  try {
    return new URL(raw);
  } catch {
    return null;
  }
}

function isLocalHost(url: URL): boolean {
  return url.hostname === 'localhost' || url.hostname === '127.0.0.1';
}

export function loadConfig(env: RawEnv, isProduction: boolean, origin: string): ConfigResult {
  const errors: string[] = [];

  const apiBaseUrl = value(env.VITE_API_BASE_URL).replace(/\/+$/, '');
  const apiUrl = parseUrl(apiBaseUrl);
  if (!apiUrl) {
    errors.push('VITE_API_BASE_URL must be an absolute URL.');
  } else if (apiUrl.protocol !== 'https:' && !(apiUrl.protocol === 'http:' && isLocalHost(apiUrl))) {
    errors.push('VITE_API_BASE_URL must use https (http is allowed only for localhost).');
  }

  const authEnabled = value(env.VITE_AUTH_ENABLED).toLowerCase() === 'true';
  if (isProduction && !authEnabled) {
    errors.push('VITE_AUTH_ENABLED must be true for production builds.');
  }

  let auth: AuthConfig | null = null;
  if (authEnabled) {
    const clientId = value(env.VITE_ENTRA_CLIENT_ID);
    const tenantId = value(env.VITE_ENTRA_TENANT_ID);
    const instance = (value(env.VITE_ENTRA_INSTANCE) || DEFAULT_INSTANCE).replace(/\/+$/, '');
    const redirectUri = value(env.VITE_ENTRA_REDIRECT_URI) || origin;
    const apiScope = value(env.VITE_ENTRA_API_SCOPE) || `api://${clientId}/CloudOps.ReadWrite`;

    if (!GUID_PATTERN.test(clientId)) {
      errors.push('VITE_ENTRA_CLIENT_ID must be the application (client) ID GUID.');
    }
    if (!tenantId) {
      errors.push('VITE_ENTRA_TENANT_ID is required when VITE_AUTH_ENABLED is true.');
    }
    if (parseUrl(instance)?.protocol !== 'https:') {
      errors.push('VITE_ENTRA_INSTANCE must be an https URL.');
    }
    if (!parseUrl(redirectUri)) {
      errors.push('VITE_ENTRA_REDIRECT_URI must be an absolute URL.');
    }

    auth = {
      clientId,
      authority: `${instance}/${tenantId}`,
      redirectUri,
      apiScope,
    };
  }

  return errors.length > 0 ? { ok: false, errors } : { ok: true, config: { apiBaseUrl, auth } };
}
