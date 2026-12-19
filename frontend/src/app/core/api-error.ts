import { HttpErrorResponse } from '@angular/common/http';

export interface ApiError {
  status: number;
  code: string;
  message: string;
}

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: 0, code: 'UnknownError', message: 'Something went wrong. Please try again.' };
  }

  if (error.status === 0) {
    return {
      status: 0,
      code: 'NetworkError',
      message: 'Cannot reach the server. Make sure both backend services are running.',
    };
  }

  const body = error.error as Record<string, unknown> | null;
  const code = typeof body?.['code'] === 'string' ? (body['code'] as string) : `Http${error.status}`;
  let message = typeof body?.['detail'] === 'string' ? (body['detail'] as string) : '';

  if (!message && body?.['errors'] && typeof body['errors'] === 'object') {
    const errors = body['errors'] as Record<string, string[] | string>;
    const first = Object.values(errors)[0];
    message = Array.isArray(first) ? (first[0] ?? '') : (first ?? '');
  }

  if (!message) {
    message = typeof body?.['title'] === 'string' ? (body['title'] as string) : error.message;
  }

  return { status: error.status, code, message: message || 'Request failed.' };
}
