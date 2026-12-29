import type { AxiosInstance } from 'axios';

export interface ApiHealthResponse {
  status: string;
  service: string;
  timestamp: string;
}

export interface CloudHealthSnapshot {
  api: ApiHealthResponse;
  readyText: string;
  latencyMs: number;
}

export function createHealthApi(client: AxiosInstance) {
  return {
    async check(): Promise<CloudHealthSnapshot> {
      const started = performance.now();
      const [apiRes, readyRes] = await Promise.all([
        client.get<ApiHealthResponse>('/api/health'),
        client.get<string>('/health/ready', { responseType: 'text' }),
      ]);
      const latencyMs = Math.round(performance.now() - started);
      return {
        api: apiRes.data,
        readyText: typeof readyRes.data === 'string' ? readyRes.data : 'Healthy',
        latencyMs,
      };
    },
  };
}

export type HealthApi = ReturnType<typeof createHealthApi>;
