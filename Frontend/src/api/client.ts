import axios, { type AxiosInstance, type InternalAxiosRequestConfig } from 'axios';
import { toApiError } from './errors';

export type TokenProvider = (options?: { forceRefresh?: boolean }) => Promise<string>;

interface RetryableConfig extends InternalAxiosRequestConfig {
  _authRetried?: boolean;
}

const ANONYMOUS_PATHS = ['/health/live', '/health/ready', '/api/health'];

function isAnonymous(url: string | undefined): boolean {
  return !!url && ANONYMOUS_PATHS.some((path) => url.startsWith(path));
}

export function createApiClient(baseURL: string, tokenProvider: TokenProvider | null): AxiosInstance {
  const client = axios.create({
    baseURL,
    timeout: 30_000,
    headers: { Accept: 'application/json' },
  });

  client.interceptors.request.use(async (config) => {
    config.headers.set('X-Correlation-ID', crypto.randomUUID());
    if (tokenProvider && !isAnonymous(config.url)) {
      config.headers.set('Authorization', `Bearer ${await tokenProvider()}`);
    }
    return config;
  });

  client.interceptors.response.use(
    (response) => response,
    async (error) => {
      const config = error?.config as RetryableConfig | undefined;
      if (tokenProvider && config && error?.response?.status === 401 && !config._authRetried) {
        config._authRetried = true;
        config.headers.set('Authorization', `Bearer ${await tokenProvider({ forceRefresh: true })}`);
        return client.request(config);
      }
      throw toApiError(error);
    },
  );

  return client;
}
