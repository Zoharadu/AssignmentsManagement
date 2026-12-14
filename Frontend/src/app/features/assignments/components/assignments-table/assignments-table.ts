import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatCheckbox, MatCheckboxChange } from '@angular/material/checkbox';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { MatTableModule } from '@angular/material/table';
import { MatTooltip } from '@angular/material/tooltip';

import { getIsraelDateOnly } from '../../../../core/dates/israel-business-date';
import { Assignment } from '../../models/assignment.model';
import { getTaskTypeDisplayName } from '../../models/task-type.model';

export interface AssignmentStatusChange {
  assignmentId: number;
  isCompleted: boolean;
}

@Component({
  selector: 'app-assignments-table',
  imports: [
    MatCheckbox,
    MatIconButton,
    MatProgressSpinner,
    MatTableModule,
    MatTooltip,
    NgOptimizedImage,
  ],
  templateUrl: './assignments-table.html',
  styleUrl: './assignments-table.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssignmentsTableComponent {
  readonly assignments = input.required<readonly Assignment[]>();
  readonly statusDrafts = input.required<Readonly<Record<number, boolean>>>();
  readonly busyAssignmentIds = input.required<ReadonlySet<number>>();
  readonly readOnly = input(false);

  readonly statusDraftChanged = output<AssignmentStatusChange>();
  readonly statusUpdateRequested = output<AssignmentStatusChange>();
  readonly editRequested = output<Assignment>();
  readonly deleteRequested = output<Assignment>();
  readonly archiveRequested = output<Assignment>();
  readonly restoreRequested = output<Assignment>();

  protected readonly displayedColumns = computed(() => {
    const columns = [
      'id',
      'taskType',
      'name',
      'description',
      'startDate',
      'endDate',
      'recurring',
      'completed',
      'archived',
    ];

    return this.readOnly() ? columns : [...columns, 'actions'];
  });

  protected readonly getTaskTypeDisplayName = getTaskTypeDisplayName;

  protected requestedStatus(assignment: Assignment): boolean {
    return this.statusDrafts()[assignment.id] ?? assignment.isCompleted;
  }

  protected isStatusChanged(assignment: Assignment): boolean {
    return this.requestedStatus(assignment) !== assignment.isCompleted;
  }

  protected isBusy(assignmentId: number): boolean {
    return this.busyAssignmentIds().has(assignmentId);
  }

  protected isCompletionBlocked(assignment: Assignment): boolean {
    return !assignment.isCompleted && assignment.startDate > getIsraelDateOnly();
  }

  protected completionTooltip(assignment: Assignment): string {
    return this.isCompletionBlocked(assignment)
      ? 'לא ניתן להשלים את המשימה לפני תאריך ההתחלה שלה.'
      : '';
  }

  protected onStatusDraftChange(assignmentId: number, event: MatCheckboxChange): void {
    this.statusDraftChanged.emit({ assignmentId, isCompleted: event.checked });
  }

  protected requestStatusUpdate(assignment: Assignment): void {
    this.statusUpdateRequested.emit({
      assignmentId: assignment.id,
      isCompleted: this.requestedStatus(assignment),
    });
  }

  protected descriptionText(description: string | null): string {
    return description?.trim() || '—';
  }

  protected formatDate(value: string | null): string {
    if (!value) {
      return '—';
    }

    const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
    return match ? `${match[3]}/${match[2]}/${match[1]}` : '—';
  }

  protected trackByAssignmentId(_index: number, assignment: Assignment): number {
    return assignment.id;
  }
}
