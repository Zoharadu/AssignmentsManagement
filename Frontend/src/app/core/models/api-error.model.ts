export interface ApiProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
}

export interface ApiValidationProblemDetails extends ApiProblemDetails {
  errors: Readonly<Record<string, readonly string[]>>;
}

export class ApiRequestError extends Error {
  override readonly name = 'ApiRequestError';

  constructor(
    readonly status: number,
    message: string,
    readonly problemDetails: ApiProblemDetails | ApiValidationProblemDetails | null,
  ) {
    super(message);
  }
}
