import { Pipe, PipeTransform } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { errorMessage } from './validators';

/**
 * {{ form.controls.amount | fieldError }} inside <mat-error>. Impure because the control's errors change without
 * the control reference changing.
 */
@Pipe({ name: 'fieldError', pure: false })
export class FieldErrorPipe implements PipeTransform {
  transform(control: AbstractControl | null): string | null {
    return errorMessage(control);
  }
}
