import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatOption } from '@angular/material/core';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { MatSelect } from '@angular/material/select';

import { getIsraelDateOnly } from '../../../../core/dates/israel-business-date';
import { Assignment, CreateAssignmentRequest, DateOnlyString } from '../../models/assignment.model';
import { getTaskTypeDisplayName, TaskType } from '../../models/task-type.model';

const maxNameLength = 200;
const maxDescriptionLength = 2000;

const nonWhitespaceValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value: unknown = control.value;
  return typeof value === 'string' && value.trim().length > 0 ? null : { whitespace: true };
};

const validDateValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value: unknown = control.value;

  if (value === null || value === '') {
    return null;
  }

  return value instanceof Date && !Number.isNaN(value.getTime()) ? null : { invalidDate: true };
};

export function parseDateOnly(value: DateOnlyString): Date | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);

  if (!match) {
    return null;
  }

  const year = Number(match[1]);
  const month = Number(match[2]) - 1;
  const day = Number(match[3]);
  const date = new Date(0);

  date.setHours(0, 0, 0, 0);
  date.setFullYear(year, month, day);

  return date.getFullYear() === year && date.getMonth() === month && date.getDate() === day
    ? date
    : null;
}

export function formatDateOnly(date: Date): DateOnlyString {
  if (Number.isNaN(date.getTime())) {
    throw new Error('Cannot format an invalid date.');
  }

  const year = String(date.getFullYear()).padStart(4, '0');
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function formatDateInputValue(value: string): string {
  const separatedDateParts = /^\s*(\d{1,2})\D+(\d{1,2})\D+(\d{1,4})\s*$/.exec(value);

  if (separatedDateParts) {
    return `${separatedDateParts[1]}/${separatedDateParts[2]}/${separatedDateParts[3]}`;
  }

  if (value.includes('/')) {
    const parts = value.split('/').slice(0, 3);
    const day = parts[0].replace(/\D/g, '').slice(0, 2);
    const month = (parts[1] ?? '').replace(/\D/g, '').slice(0, 2);
    const year = (parts[2] ?? '').replace(/\D/g, '').slice(0, 4);
    let formattedValue = day;

    if (parts.length > 1 || day.length === 2) {
      formattedValue += '/';
    }

    if (parts.length > 1) {
      formattedValue += month;
    }

    if (parts.length > 2 || (parts.length === 2 && month.length === 2)) {
      formattedValue += '/';
    }

    if (parts.length > 2) {
      formattedValue += year;
    }

    return formattedValue;
  }

  const digits = value.replace(/\D/g, '').slice(0, 8);

  if (digits.length < 2) {
    return digits;
  }

  if (digits.length === 2) {
    return `${digits}/`;
  }

  if (digits.length < 4) {
    return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  }

  if (digits.length === 4) {
    return `${digits.slice(0, 2)}/${digits.slice(2)}/`;
  }

  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
}

export function normalizeDateInputValue(value: string): string {
  const completeDateParts = /^\s*(\d{1,2})\D+(\d{1,2})\D+(\d{4})\s*$/.exec(value);

  if (!completeDateParts) {
    return formatDateInputValue(value);
  }

  const day = completeDateParts[1].padStart(2, '0');
  const month = completeDateParts[2].padStart(2, '0');
  return `${day}/${month}/${completeDateParts[3]}`;
}

@Component({
  selector: 'app-assignment-form',
  imports: [
    MatButton,
    MatCheckbox,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatError,
    MatFormField,
    MatHint,
    MatInput,
    MatLabel,
    MatOption,
    MatProgressSpinner,
    MatSelect,
    ReactiveFormsModule,
  ],
  templateUrl: './assignment-form.html',
  styleUrl: './assignment-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssignmentFormComponent {
  readonly assignment = input<Assignment | null>(null);
  readonly taskTypes = input.required<readonly TaskType[]>();
  readonly isSaving = input(false);

  readonly saveRequested = output<CreateAssignmentRequest>();
  readonly cancelRequested = output<void>();

  private availableTaskTypeIds = new Set<number>();
  private readonly availableTaskTypeValidator: ValidatorFn = (
    control: AbstractControl,
  ): ValidationErrors | null => {
    const value: unknown = control.value;

    if (value === null || value === '') {
      return null;
    }

    return typeof value === 'number' && this.availableTaskTypeIds.has(value)
      ? null
      : { unavailableTaskType: true };
  };
  private readonly startDateBusinessValidator: ValidatorFn = (
    control: AbstractControl,
  ): ValidationErrors | null => {
    const value: unknown = control.value;

    if (!(value instanceof Date) || Number.isNaN(value.getTime())) {
      return null;
    }

    const startDate = formatDateOnly(value);
    const assignment = this.assignment();

    if (assignment && startDate === assignment.startDate) {
      return null;
    }

    if (startDate < getIsraelDateOnly()) {
      return { startDateInPast: true };
    }

    if (assignment?.isCompleted && assignment.endDate) {
      const endTimestamp = new Date(assignment.endDate);

      if (!Number.isNaN(endTimestamp.getTime()) && startDate > getIsraelDateOnly(endTimestamp)) {
        return { startDateAfterCompletion: true };
      }
    }

    return null;
  };

  readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        nonWhitespaceValidator,
        Validators.maxLength(maxNameLength),
      ],
    }),
    startDate: new FormControl<Date | null>(null, {
      validators: [Validators.required, validDateValidator, this.startDateBusinessValidator],
    }),
    taskTypeId: new FormControl<number | null>(null, {
      validators: [Validators.required, this.availableTaskTypeValidator],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(maxDescriptionLength)],
    }),
    isRecurring: new FormControl(false, { nonNullable: true }),
  });

  protected readonly isEditing = computed(() => this.assignment() !== null);
  protected readonly getTaskTypeDisplayName = getTaskTypeDisplayName;
  protected readonly maxNameLength = maxNameLength;
  protected readonly maxDescriptionLength = maxDescriptionLength;
  protected get minimumStartDate(): Date | null {
    return this.isEditing() ? null : parseDateOnly(getIsraelDateOnly());
  }

  constructor() {
    effect(() => {
      const assignment = this.assignment();
      this.resetForm(assignment);
    });

    effect(() => {
      this.availableTaskTypeIds = new Set(this.taskTypes().map((taskType) => taskType.id));
      this.form.controls.taskTypeId.updateValueAndValidity({ emitEvent: false });
    });
  }

  protected formatStartDateInput(event: Event): void {
    if (!(event.target instanceof HTMLInputElement)) {
      return;
    }

    const input = event.target;
    let rawValue = input.value;
    let caretPosition = input.selectionStart ?? rawValue.length;

    if (
      event instanceof InputEvent &&
      event.inputType === 'deleteContentBackward' &&
      (/^\d{2}$/.test(rawValue) || /^\d{2}\/\d{2}$/.test(rawValue))
    ) {
      rawValue = rawValue.slice(0, -1);
      caretPosition = Math.max(0, caretPosition - 1);
    }

    const digitCountBeforeCaret = rawValue.slice(0, caretPosition).replace(/\D/g, '').length;
    const formattedValue = formatDateInputValue(rawValue);

    if (formattedValue === input.value) {
      return;
    }

    input.value = formattedValue;
    input.dispatchEvent(new Event('input', { bubbles: true }));

    const nextCaretPosition = this.findDateInputCaret(formattedValue, digitCountBeforeCaret);
    input.setSelectionRange(nextCaretPosition, nextCaretPosition);
  }

  protected normalizeStartDateInput(event: FocusEvent): void {
    if (!(event.target instanceof HTMLInputElement)) {
      return;
    }

    const input = event.target;
    const normalizedValue = normalizeDateInputValue(input.value);

    if (normalizedValue === input.value) {
      return;
    }

    input.value = normalizedValue;
    input.dispatchEvent(new Event('input', { bubbles: true }));
  }

  protected submit(): void {
    if (this.isSaving() || (this.isEditing() && this.form.pristine)) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();

    if (value.startDate === null || value.taskTypeId === null) {
      return;
    }

    const description = value.description.trim();

    this.saveRequested.emit({
      name: value.name.trim(),
      startDate: formatDateOnly(value.startDate),
      taskTypeId: value.taskTypeId,
      description: description.length > 0 ? description : null,
      isRecurring: value.isRecurring,
    });
  }

  private resetForm(assignment: Assignment | null): void {
    this.form.reset(
      assignment
        ? {
            name: assignment.name,
            startDate: parseDateOnly(assignment.startDate),
            taskTypeId: assignment.taskTypeId,
            description: assignment.description ?? '',
            isRecurring: assignment.isRecurring,
          }
        : {
            name: '',
            startDate: null,
            taskTypeId: null,
            description: '',
            isRecurring: false,
          },
      { emitEvent: false },
    );
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.controls.startDate.updateValueAndValidity({ emitEvent: false });
  }

  private findDateInputCaret(value: string, digitCount: number): number {
    if (digitCount === 0) {
      return 0;
    }

    let encounteredDigits = 0;

    for (let index = 0; index < value.length; index += 1) {
      if (/\d/.test(value[index])) {
        encounteredDigits += 1;
      }

      if (encounteredDigits === digitCount) {
        let position = index + 1;

        while (value[position] === '/') {
          position += 1;
        }

        return position;
      }
    }

    return value.length;
  }
}
