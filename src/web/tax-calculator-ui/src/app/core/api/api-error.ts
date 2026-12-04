import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl } from '@angular/forms';

export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

const GENERIC_ERROR = 'Something went wrong. Please try again.';

export function problemFrom(error: unknown): ProblemDetails | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    return error.error as ProblemDetails;
  }
  return null;
}

/**
 * Converts an API field path to an Angular form path: "otherIncome[0].taxDeducted" -> "otherIncome.0.taxDeducted".
 */
export function toControlPath(field: string): string {
  return field.replace(/\[(\d+)\]/g, '.$1');
}

/**
 * Shows server validation errors (400/409 ValidationProblemDetails) on the matching form controls.
 * Returns a message for anything that could not be attached to a control, or null if every error was placed.
 */
export function applyServerErrors(form: AbstractControl, error: unknown): string | null {
  const problem = problemFrom(error);
  if (!problem) {
    return error instanceof HttpErrorResponse && error.status === 0
      ? 'Cannot reach the server. Check your connection and try again.'
      : GENERIC_ERROR;
  }

  if (!problem.errors) {
    return problem.detail ?? problem.title ?? GENERIC_ERROR;
  }

  const unplaced: string[] = [];
  for (const [field, messages] of Object.entries(problem.errors)) {
    const control = form.get(toControlPath(field));
    if (control) {
      control.setErrors({ ...control.errors, server: messages[0] });
      control.markAsTouched();
    } else {
      unplaced.push(...messages);
    }
  }
  return unplaced.length ? unplaced.join(' ') : null;
}

/** A message for errors that are not tied to a form, e.g. a failed delete. */
export function errorMessage(error: unknown): string {
  const problem = problemFrom(error);
  const firstFieldError = problem?.errors ? Object.values(problem.errors)[0]?.[0] : undefined;
  return firstFieldError ?? problem?.detail ?? problem?.title ?? GENERIC_ERROR;
}
