import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';

import {
  ApiProblemDetails,
  ApiRequestError,
  ApiValidationProblemDetails,
} from '../models/api-error.model';

export const apiErrorInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    catchError((error: unknown) => throwError(() => createApiRequestError(error))),
  );

function createApiRequestError(error: unknown): ApiRequestError {
  if (!(error instanceof HttpErrorResponse)) {
    return new ApiRequestError(0, 'לא ניתן היה להשלים את הבקשה. נסו שוב.', null);
  }

  const problemDetails = parseProblemDetails(error.error);
  const message = getFriendlyMessage(error.status, problemDetails);

  return new ApiRequestError(error.status, message, problemDetails);
}

function getFriendlyMessage(
  status: number,
  problemDetails: ApiProblemDetails | ApiValidationProblemDetails | null,
): string {
  switch (status) {
    case 0:
      return 'לא ניתן להתחבר לשרת. בדקו את החיבור ונסו שוב.';
    case 400: {
      const businessValidationMessage = getBusinessValidationMessage(problemDetails?.detail);
      return businessValidationMessage ?? (isValidationProblem(problemDetails)
        ? 'חלק מהפרטים אינם תקינים. בדקו את השדות ונסו שוב.'
        : 'הבקשה מכילה פרטים שאינם תקינים.');
    }
    case 401:
      return 'נדרשת הזדהות כדי לגשת למשאב זה.';
    case 403:
      return 'אין לך הרשאה לבצע פעולה זו.';
    case 404:
      return 'הפריט המבוקש לא נמצא.';
    case 409:
      return 'הפריט השתנה במהלך העבודה. רעננו את הנתונים ונסו שוב.';
    case 500:
      return 'אירעה שגיאה בלתי צפויה. נסו שוב מאוחר יותר.';
    default:
      return 'לא ניתן היה להשלים את הבקשה. נסו שוב.';
  }
}

function getBusinessValidationMessage(detail: string | undefined): string | null {
  switch (detail) {
    case "Start date cannot be before today's date in Israel.":
      return 'תאריך ההתחלה חייב להיות היום או תאריך עתידי.';
    case 'An assignment cannot be completed before its start date.':
      return 'לא ניתן להשלים את המשימה לפני תאריך ההתחלה שלה.';
    case 'A completed assignment cannot start after its completion date.':
      return 'תאריך ההתחלה אינו יכול להיות מאוחר מתאריך הסיום.';
    default:
      return null;
  }
}

function parseProblemDetails(
  value: unknown,
): ApiProblemDetails | ApiValidationProblemDetails | null {
  if (!isRecord(value)) {
    return null;
  }

  const problemDetails: ApiProblemDetails = {
    type: readString(value, 'type'),
    title: readString(value, 'title'),
    status: readNumber(value, 'status'),
    detail: readString(value, 'detail'),
    instance: readString(value, 'instance'),
    traceId: readString(value, 'traceId'),
  };
  const errors = readValidationErrors(value['errors']);

  return errors ? { ...problemDetails, errors } : problemDetails;
}

function readValidationErrors(value: unknown): Readonly<Record<string, readonly string[]>> | null {
  if (!isRecord(value)) {
    return null;
  }

  const errors: Record<string, readonly string[]> = {};

  for (const [field, messages] of Object.entries(value)) {
    if (Array.isArray(messages) && messages.every((message) => typeof message === 'string')) {
      errors[field] = messages;
    }
  }

  return Object.keys(errors).length > 0 ? errors : null;
}

function readString(record: Record<string, unknown>, key: string): string | undefined {
  const value = record[key];
  return typeof value === 'string' ? value : undefined;
}

function readNumber(record: Record<string, unknown>, key: string): number | undefined {
  const value = record[key];
  return typeof value === 'number' ? value : undefined;
}

function isValidationProblem(
  problemDetails: ApiProblemDetails | ApiValidationProblemDetails | null,
): problemDetails is ApiValidationProblemDetails {
  return problemDetails !== null && 'errors' in problemDetails;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
