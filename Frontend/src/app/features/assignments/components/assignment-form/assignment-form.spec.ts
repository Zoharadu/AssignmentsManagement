import { TestBed } from '@angular/core/testing';
import { DateAdapter, MAT_DATE_FORMATS, MAT_DATE_LOCALE } from '@angular/material/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';

import { getIsraelDateOnly } from '../../../../core/dates/israel-business-date';
import { HebrewDatepickerIntl } from '../../../../core/localization/hebrew-datepicker-intl';
import {
  IsraeliDateAdapter,
  israeliDateFormats,
} from '../../../../core/localization/israeli-date-adapter';
import { Assignment, CreateAssignmentRequest } from '../../models/assignment.model';
import { TaskType } from '../../models/task-type.model';
import {
  AssignmentFormComponent,
  formatDateInputValue,
  formatDateOnly,
  normalizeDateInputValue,
  parseDateOnly,
} from './assignment-form';

describe('AssignmentFormComponent', () => {
  const taskTypes: readonly TaskType[] = [
    { id: 1, name: 'Personal' },
    { id: 2, name: 'Work' },
    { id: 3, name: 'Study' },
  ];

  const assignment: Assignment = {
    id: 42,
    name: 'Existing assignment',
    startDate: '2026-12-14',
    endDate: null,
    taskTypeId: 2,
    taskTypeName: 'Work',
    description: 'Existing description',
    isCompleted: false,
    isRecurring: true,
    isArchived: false,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AssignmentFormComponent],
      providers: [
        { provide: MAT_DATE_LOCALE, useValue: 'he-IL' },
        { provide: MAT_DATE_FORMATS, useValue: israeliDateFormats },
        { provide: DateAdapter, useClass: IsraeliDateAdapter },
        { provide: MatDatepickerIntl, useClass: HebrewDatepickerIntl },
      ],
    }).compileComponents();
  });

  it('keeps the form invalid when required fields are missing', () => {
    const fixture = createFormFixture();
    const form = fixture.componentInstance.form;

    expect(form.invalid).toBe(true);
    expect(form.controls.name.hasError('required')).toBe(true);
    expect(form.controls.startDate.hasError('required')).toBe(true);
    expect(form.controls.taskTypeId.hasError('required')).toBe(true);
  });

  it('rejects a name containing whitespace only', () => {
    const fixture = createFormFixture();
    const form = fixture.componentInstance.form;

    form.patchValue({
      name: '   ',
      startDate: new Date(2026, 11, 14),
      taskTypeId: 1,
    });

    expect(form.invalid).toBe(true);
    expect(form.controls.name.hasError('whitespace')).toBe(true);
  });

  it('accepts valid assignment details', () => {
    const fixture = createFormFixture();
    const form = fixture.componentInstance.form;
    const futureDate = parseDateOnly(offsetIsraelDate(1));

    form.setValue({
      name: 'Prepare weekly plan',
      startDate: futureDate,
      taskTypeId: 3,
      description: 'Review the study schedule',
      isRecurring: true,
    });

    expect(form.valid).toBe(true);
  });

  it('accepts today as the start date when creating an assignment', () => {
    const fixture = createFormFixture();
    const form = fixture.componentInstance.form;

    form.setValue({
      name: 'Start today',
      startDate: parseDateOnly(getIsraelDateOnly()),
      taskTypeId: 1,
      description: '',
      isRecurring: false,
    });

    expect(form.valid).toBe(true);
  });

  it('rejects a past start date when creating an assignment', () => {
    const fixture = createFormFixture();
    const control = fixture.componentInstance.form.controls.startDate;

    control.setValue(parseDateOnly(offsetIsraelDate(-1)));

    expect(control.hasError('startDateInPast')).toBe(true);
  });

  it('allows an old unchanged start date while editing other details', () => {
    const oldAssignment = { ...assignment, startDate: '2000-01-01' };
    const fixture = createFormFixture(oldAssignment);
    const form = fixture.componentInstance.form;

    form.controls.name.setValue('Updated assignment name');

    expect(form.controls.startDate.valid).toBe(true);
    expect(form.valid).toBe(true);
  });

  it('rejects a changed start date in the past while editing', () => {
    const currentAssignment = { ...assignment, startDate: getIsraelDateOnly() };
    const fixture = createFormFixture(currentAssignment);
    const control = fixture.componentInstance.form.controls.startDate;

    control.setValue(parseDateOnly(offsetIsraelDate(-1)));

    expect(control.hasError('startDateInPast')).toBe(true);
  });

  it('rejects a completed assignment start date after its end date', () => {
    const today = getIsraelDateOnly();
    const completedAssignment: Assignment = {
      ...assignment,
      startDate: today,
      endDate: `${today}T12:00:00Z`,
      isCompleted: true,
    };
    const fixture = createFormFixture(completedAssignment);
    const control = fixture.componentInstance.form.controls.startDate;

    control.setValue(parseDateOnly(offsetIsraelDate(1)));

    expect(control.hasError('startDateAfterCompletion')).toBe(true);
  });

  it('loads the existing assignment without changing its date', () => {
    const fixture = createFormFixture(assignment);
    const value = fixture.componentInstance.form.getRawValue();

    expect(value.name).toBe(assignment.name);
    expect(value.taskTypeId).toBe(assignment.taskTypeId);
    expect(value.description).toBe(assignment.description);
    expect(value.isRecurring).toBe(true);
    expect(value.startDate && formatDateOnly(value.startDate)).toBe(assignment.startDate);
  });

  it('emits a complete request with a DateOnly value', () => {
    const fixture = createFormFixture();
    const component = fixture.componentInstance;
    const futureDate = offsetIsraelDate(1);
    let emittedRequest: CreateAssignmentRequest | undefined;

    component.saveRequested.subscribe((request) => (emittedRequest = request));
    component.form.setValue({
      name: '  Prepare presentation  ',
      startDate: parseDateOnly(futureDate),
      taskTypeId: 2,
      description: '  Final review  ',
      isRecurring: false,
    });
    fixture.detectChanges();

    const submitButton = fixture.nativeElement.querySelector(
      'button[type="submit"]',
    ) as HTMLButtonElement;
    submitButton.click();

    expect(emittedRequest).toEqual({
      name: 'Prepare presentation',
      startDate: futureDate,
      taskTypeId: 2,
      description: 'Final review',
      isRecurring: false,
    });
  });

  it('round-trips a DateOnly value without shifting the calendar day', () => {
    const date = parseDateOnly('2026-03-27');

    expect(date).not.toBeNull();
    expect(date && formatDateOnly(date)).toBe('2026-03-27');
  });

  it('adds date separators automatically while typing', () => {
    expect(formatDateInputValue('14')).toBe('14/');
    expect(formatDateInputValue('1412')).toBe('14/12/');
    expect(formatDateInputValue('14122026')).toBe('14/12/2026');
  });

  it('does not pad partial date segments until the input loses focus', () => {
    expect(formatDateInputValue('1/2/2027')).toBe('1/2/2027');
    expect(normalizeDateInputValue('1/2/2027')).toBe('01/02/2027');
  });

  it('allows deleting and replacing one day digit without moving the caret', () => {
    const fixture = createFormFixture(assignment);
    const input = getStartDateInput(fixture);

    dispatchDateInput(input, '1/12/2026', 'deleteContentBackward', 1);

    expect(input.value).toBe('1/12/2026');
    expect(input.selectionStart).toBe(1);

    dispatchDateInput(input, '15/12/2026', 'insertText', 2);
    fixture.detectChanges();

    expect(input.value).toBe('15/12/2026');
    expect(input.selectionStart).toBe(2);
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2026-12-15',
    );
  });

  it('allows changing only the month of an existing date', () => {
    const fixture = createFormFixture({ ...assignment, startDate: '2027-12-14' });
    const input = getStartDateInput(fixture);

    dispatchDateInput(input, '14/1/2027', 'deleteContentBackward', 4);
    expect(input.value).toBe('14/1/2027');

    dispatchDateInput(input, '14/11/2027', 'insertText', 5);
    fixture.detectChanges();

    expect(input.value).toBe('14/11/2027');
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2027-11-14',
    );
  });

  it('allows changing only the year of an existing date', () => {
    const fixture = createFormFixture(assignment);
    const input = getStartDateInput(fixture);

    dispatchDateInput(input, '14/12/202', 'deleteContentBackward', 9);
    expect(input.value).toBe('14/12/202');

    dispatchDateInput(input, '14/12/2027', 'insertText', 10);
    fixture.detectChanges();

    expect(input.value).toBe('14/12/2027');
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2027-12-14',
    );
  });

  it('accepts a pasted date and pads short segments only on blur', () => {
    const fixture = createFormFixture();
    const input = getStartDateInput(fixture);

    dispatchDateInput(input, '1/2/2027', 'insertFromPaste', 8);
    expect(input.value).toBe('1/2/2027');

    input.dispatchEvent(new FocusEvent('blur'));
    fixture.detectChanges();

    expect(input.value).toBe('01/02/2027');
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2027-02-01',
    );
  });

  it('keeps datepicker values in DD/MM/YYYY format', () => {
    const fixture = createFormFixture();
    const input = getStartDateInput(fixture);

    fixture.componentInstance.form.controls.startDate.setValue(new Date(2027, 5, 9));
    fixture.detectChanges();

    expect(input.value).toBe('09/06/2027');
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2027-06-09',
    );
  });

  it('keeps an invalid typed date invalid', () => {
    const fixture = createFormFixture();
    const input = getStartDateInput(fixture);

    dispatchDateInput(input, '31/02/2027', 'insertText', 10);
    fixture.detectChanges();

    expect(input.value).toBe('31/02/2027');
    expect(fixture.componentInstance.form.controls.startDate.hasError('matDatepickerParse')).toBe(
      true,
    );
  });

  it('formats the visible date input and keeps a valid Date value in the form', () => {
    const fixture = createFormFixture();
    const input = fixture.nativeElement.querySelector(
      'input[formControlName="startDate"]',
    ) as HTMLInputElement;

    input.value = '31122099';
    input.dispatchEvent(
      new InputEvent('input', { bubbles: true, inputType: 'insertText', data: '6' }),
    );
    fixture.detectChanges();

    expect(input.value).toBe('31/12/2099');
    expect(fixture.componentInstance.form.controls.startDate.valid).toBe(true);
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2099-12-31',
    );
  });

  function createFormFixture(existingAssignment: Assignment | null = null) {
    const fixture = TestBed.createComponent(AssignmentFormComponent);
    fixture.componentRef.setInput('taskTypes', taskTypes);
    fixture.componentRef.setInput('assignment', existingAssignment);
    fixture.detectChanges();
    return fixture;
  }

  function getStartDateInput(fixture: ReturnType<typeof createFormFixture>): HTMLInputElement {
    return fixture.nativeElement.querySelector(
      'input[formControlName="startDate"]',
    ) as HTMLInputElement;
  }

  function dispatchDateInput(
    input: HTMLInputElement,
    value: string,
    inputType: string,
    caretPosition: number,
  ): void {
    input.value = value;
    input.setSelectionRange(caretPosition, caretPosition);
    input.dispatchEvent(new InputEvent('input', { bubbles: true, inputType }));
  }

  function offsetIsraelDate(days: number): string {
    const [year, month, day] = getIsraelDateOnly().split('-').map(Number);
    const date = new Date(Date.UTC(year, month - 1, day + days));
    return date.toISOString().slice(0, 10);
  }
});
