import { AxiosError, AxiosHeaders, type AxiosResponse } from 'axios';
import { ApiError, toApiError } from './errors';

function axiosErrorWith(status: number, data: unknown, headers: Record<string, string> = {}): AxiosError {
  const response = {
    status,
    data,
    headers: new AxiosHeaders(headers),
    statusText: '',
    config: { headers: new AxiosHeaders() },
  } as AxiosResponse;
  return new AxiosError('failed', 'ERR_BAD_RESPONSE', undefined, undefined, response);
}

describe('toApiError', () => {
  it('maps ProblemDetails detail, code and traceId', () => {
    const error = toApiError(
      axiosErrorWith(409, { title: 'Conflict', detail: 'Incident is not open.', code: 'Incident.InvalidTransition', traceId: 'abc' }),
    );

    expect(error).toBeInstanceOf(ApiError);
    expect(error.status).toBe(409);
    expect(error.message).toBe('Incident is not open.');
    expect(error.code).toBe('Incident.InvalidTransition');
    expect(error.traceId).toBe('abc');
  });

  it('falls back to the first validation message', () => {
    const error = toApiError(axiosErrorWith(400, { title: 'Validation failed', errors: { title: ['Title is required.'] } }));

    expect(error.message).toBe('Title is required.');
  });

  it('reports network failures without a response', () => {
    const error = toApiError(new AxiosError('Network Error', 'ERR_NETWORK'));

    expect(error.status).toBe(0);
    expect(error.message).toMatch(/could not be reached/);
  });
});
