import { isAxiosError } from 'axios';

interface ProblemDetailsBody {
  title?: string;
  detail?: string;
  code?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly code: string | undefined;
  readonly traceId: string | undefined;

  constructor(message: string, status: number, code?: string, traceId?: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.traceId = traceId;
  }
}

function firstValidationMessage(errors: Record<string, string[]> | undefined): string | undefined {
  if (!errors) {
    return undefined;
  }
  return Object.values(errors).flat()[0];
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) {
    return error;
  }

  if (isAxiosError(error)) {
    if (!error.response) {
      return new ApiError('The CloudOps API could not be reached. Check your connection and try again.', 0);
    }

    const body = (error.response.data ?? {}) as ProblemDetailsBody;
    const traceId = body.traceId ?? (error.response.headers['x-correlation-id'] as string | undefined);
    const message =
      body.detail ??
      firstValidationMessage(body.errors) ??
      body.title ??
      `Request failed with status ${error.response.status}.`;

    return new ApiError(message, error.response.status, body.code, traceId);
  }

  return new ApiError('An unexpected error occurred.', 0);
}
