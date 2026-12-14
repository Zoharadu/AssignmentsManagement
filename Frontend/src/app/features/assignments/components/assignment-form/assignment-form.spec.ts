import { TestBed } from '@angular/core/testing';
import { DateAdapter, MAT_DATE_FORMATS, MAT_DATE_LOCALE } from '@angular/material/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';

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

    form.setValue({
      name: 'Prepare weekly plan',
      startDate: new Date(2026, 11, 14),
      taskTypeId: 3,
      description: 'Review the study schedule',
      isRecurring: true,
    });

    expect(form.valid).toBe(true);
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
    let emittedRequest: CreateAssignmentRequest | undefined;

    component.saveRequested.subscribe((request) => (emittedRequest = request));
    component.form.setValue({
      name: '  Prepare presentation  ',
      startDate: new Date(2027, 0, 5),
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
      startDate: '2027-01-05',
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

  it('formats the visible date input and keeps a valid Date value in the form', () => {
    const fixture = createFormFixture();
    const input = fixture.nativeElement.querySelector(
      'input[formControlName="startDate"]',
    ) as HTMLInputElement;

    input.value = '14122026';
    input.dispatchEvent(
      new InputEvent('input', { bubbles: true, inputType: 'insertText', data: '6' }),
    );
    fixture.detectChanges();

    expect(input.value).toBe('14/12/2026');
    expect(fixture.componentInstance.form.controls.startDate.valid).toBe(true);
    expect(formatDateOnly(fixture.componentInstance.form.controls.startDate.value!)).toBe(
      '2026-12-14',
    );
  });

  function createFormFixture(existingAssignment: Assignment | null = null) {
    const fixture = TestBed.createComponent(AssignmentFormComponent);
    fixture.componentRef.setInput('taskTypes', taskTypes);
    fixture.componentRef.setInput('assignment', existingAssignment);
    fixture.detectChanges();
    return fixture;
  }
});
