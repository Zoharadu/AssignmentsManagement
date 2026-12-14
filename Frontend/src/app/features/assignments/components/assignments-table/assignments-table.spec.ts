import { TestBed } from '@angular/core/testing';

import { Assignment } from '../../models/assignment.model';
import { AssignmentStatusChange, AssignmentsTableComponent } from './assignments-table';

describe('AssignmentsTableComponent', () => {
  const assignment: Assignment = {
    id: 42,
    name: 'Integration test assignment',
    startDate: '2026-12-14',
    endDate: null,
    taskTypeId: 1,
    taskTypeName: 'Personal',
    description: null,
    isCompleted: false,
    isRecurring: false,
    isArchived: false,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AssignmentsTableComponent],
    }).compileComponents();
  });

  it('emits the requested completion status and enables the save action', () => {
    const fixture = TestBed.createComponent(AssignmentsTableComponent);
    const component = fixture.componentInstance;
    let draftChange: AssignmentStatusChange | undefined;
    let updateRequest: AssignmentStatusChange | undefined;

    fixture.componentRef.setInput('assignments', [assignment]);
    fixture.componentRef.setInput('statusDrafts', { 42: false });
    fixture.componentRef.setInput('busyAssignmentIds', new Set<number>());
    component.statusDraftChanged.subscribe((change) => (draftChange = change));
    component.statusUpdateRequested.subscribe((change) => (updateRequest = change));
    fixture.detectChanges();

    const checkbox = fixture.nativeElement.querySelector(
      'input[type="checkbox"]',
    ) as HTMLInputElement;
    checkbox.click();

    expect(draftChange).toEqual({ assignmentId: 42, isCompleted: true });

    fixture.componentRef.setInput('statusDrafts', { 42: true });
    fixture.detectChanges();

    const saveButton = fixture.nativeElement.querySelector(
      'button[aria-label^="עדכון סטטוס"]',
    ) as HTMLButtonElement;
    expect(saveButton.disabled).toBe(false);
    saveButton.click();

    expect(updateRequest).toEqual({ assignmentId: 42, isCompleted: true });
  });

  it('emits archive and restore events for the correct assignment', () => {
    const fixture = TestBed.createComponent(AssignmentsTableComponent);
    const component = fixture.componentInstance;
    let archivedAssignment: Assignment | undefined;
    let restoredAssignment: Assignment | undefined;

    fixture.componentRef.setInput('assignments', [assignment]);
    fixture.componentRef.setInput('statusDrafts', { 42: false });
    fixture.componentRef.setInput('busyAssignmentIds', new Set<number>());
    component.archiveRequested.subscribe((value) => (archivedAssignment = value));
    component.restoreRequested.subscribe((value) => (restoredAssignment = value));
    fixture.detectChanges();

    const archiveButton = fixture.nativeElement.querySelector(
      'button[aria-label^="העברת המשימה לארכיון"]',
    ) as HTMLButtonElement;
    archiveButton.click();
    expect(archivedAssignment?.id).toBe(42);

    const archived = { ...assignment, isArchived: true };
    fixture.componentRef.setInput('assignments', [archived]);
    fixture.detectChanges();

    const restoreButton = fixture.nativeElement.querySelector(
      'button[aria-label^="שחזור המשימה"]',
    ) as HTMLButtonElement;
    restoreButton.click();
    expect(restoredAssignment?.id).toBe(42);
  });
});
