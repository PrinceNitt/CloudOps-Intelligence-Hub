import { loadConfig } from './config';

const origin = 'http://localhost:5173';
const clientId = 'aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee';

describe('loadConfig', () => {
  it('allows local http API with auth disabled in development', () => {
    const result = loadConfig({ VITE_API_BASE_URL: 'http://localhost:7071/' }, false, origin);

    expect(result).toEqual({ ok: true, config: { apiBaseUrl: 'http://localhost:7071', auth: null } });
  });

  it('rejects production builds without auth', () => {
    const result = loadConfig({ VITE_API_BASE_URL: 'https://api.example.test' }, true, origin);

    expect(result.ok).toBe(false);
  });

  it('rejects non-https remote API URLs', () => {
    const result = loadConfig({ VITE_API_BASE_URL: 'http://api.example.test' }, false, origin);

    expect(result.ok).toBe(false);
  });

  it('derives authority, redirect URI and API scope', () => {
    const result = loadConfig(
      {
        VITE_API_BASE_URL: 'https://api.example.test',
        VITE_AUTH_ENABLED: 'true',
        VITE_ENTRA_CLIENT_ID: clientId,
        VITE_ENTRA_TENANT_ID: 'tenant-id',
      },
      true,
      'https://app.example.test',
    );

    expect(result).toEqual({
      ok: true,
      config: {
        apiBaseUrl: 'https://api.example.test',
        auth: {
          clientId,
          authority: 'https://login.microsoftonline.com/tenant-id',
          redirectUri: 'https://app.example.test',
          apiScope: `api://${clientId}/CloudOps.ReadWrite`,
        },
      },
    });
  });

  it('requires a client ID GUID and tenant when auth is enabled', () => {
    const result = loadConfig(
      { VITE_API_BASE_URL: 'https://api.example.test', VITE_AUTH_ENABLED: 'true' },
      false,
      origin,
    );

    expect(result.ok).toBe(false);
    if (!result.ok) {
      expect(result.errors).toHaveLength(2);
    }
  });
});
