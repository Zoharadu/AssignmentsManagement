import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { Observable, catchError, firstValueFrom, map, of, switchMap, tap } from 'rxjs';

import { getIsraelDateOnly } from '../../../../core/dates/israel-business-date';
import { ApiRequestError } from '../../../../core/models/api-error.model';
import { AssignmentFiltersComponent } from '../../components/assignment-filters/assignment-filters';
import {
  AssignmentStatusChange,
  AssignmentsTableComponent,
} from '../../components/assignments-table/assignments-table';
import { DeleteAssignmentDialogComponent } from '../../components/delete-assignment-dialog/delete-assignment-dialog';
import { Assignment, AssignmentFilter } from '../../models/assignment.model';
import { TaskType } from '../../models/task-type.model';
import { AssignmentService } from '../../services/assignment.service';
import { TaskTypeService } from '../../services/task-type.service';

interface AssignmentsLoadResult {
  assignments: readonly Assignment[] | null;
  error: string | null;
}

interface TaskTypesLoadResult {
  taskTypes: readonly TaskType[] | null;
  error: string | null;
}

@Component({
  selector: 'app-assignments-page',
  imports: [
    AssignmentFiltersComponent,
    AssignmentsTableComponent,
    MatButton,
    MatProgressBar,
    MatProgressSpinner,
    RouterLink,
  ],
  templateUrl: './assignment-list-page.html',
  styleUrl: './assignment-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssignmentsPageComponent {
  private readonly assignmentService = inject(AssignmentService);
  private readonly taskTypeService = inject(TaskTypeService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly assignments = signal<readonly Assignment[]>([]);
  protected readonly taskTypes = signal<readonly TaskType[]>([]);
  protected readonly filter = signal<AssignmentFilter>({ includeArchived: false });
  protected readonly statusDrafts = signal<Readonly<Record<number, boolean>>>({});
  protected readonly busyAssignmentIds = signal<ReadonlySet<number>>(new Set<number>());
  protected readonly isAssignmentsLoading = signal(true);
  protected readonly isTaskTypesLoading = signal(true);
  protected readonly assignmentsLoadError = signal<string | null>(null);
  protected readonly taskTypesLoadError = signal<string | null>(null);

  private readonly assignmentsReloadVersion = signal(0);
  private readonly taskTypesReloadVersion = signal(0);
  private readonly assignmentsRequest = computed(() => ({
    filter: this.filter(),
    reloadVersion: this.assignmentsReloadVersion(),
  }));
  private readonly assignmentsRequest$ = toObservable(this.assignmentsRequest);
  private readonly taskTypesRequest$ = toObservable(this.taskTypesReloadVersion);

  protected readonly displayedCount = computed(() => this.assignments().length);
  protected readonly displayedCountLabel = computed(() => {
    const count = this.displayedCount();
    return count === 1 ? 'משימה אחת מוצגת' : `${count} משימות מוצגות`;
  });
  protected readonly hasActiveFilters = computed(() => {
    const filter = this.filter();
    return (
      filter.includeArchived === true ||
      filter.taskTypeId !== undefined ||
      filter.isCompleted !== undefined
    );
  });
  protected readonly screenError = computed(
    () => this.assignmentsLoadError() ?? this.taskTypesLoadError(),
  );
  protected readonly isInitialLoading = computed(
    () =>
      (this.isAssignmentsLoading() && this.assignments().length === 0) ||
      (this.isTaskTypesLoading() && this.taskTypes().length === 0),
  );

  constructor() {
    this.connectAssignmentsStream();
    this.connectTaskTypesStream();
  }

  protected setTaskTypeFilter(taskTypeId: number | null): void {
    this.filter.update((current) => ({
      ...current,
      taskTypeId: taskTypeId ?? undefined,
    }));
  }

  protected setCompletionFilter(isCompleted: boolean | null): void {
    this.filter.update((current) => ({
      ...current,
      isCompleted: isCompleted ?? undefined,
    }));
  }

  protected setIncludeArchived(includeArchived: boolean): void {
    this.filter.update((current) => ({ ...current, includeArchived }));
  }

  protected resetFilters(): void {
    this.filter.set({ includeArchived: false });
  }

  protected retryLoad(): void {
    if (this.assignmentsLoadError()) {
      this.reloadAssignments();
    }

    if (this.taskTypesLoadError()) {
      this.taskTypesReloadVersion.update((version) => version + 1);
    }
  }

  protected navigateToCreate(): void {
    void this.router.navigate(['/assignments/new']);
  }

  protected navigateToEdit(assignment: Assignment): void {
    void this.router.navigate(['/assignments', assignment.id, 'edit']);
  }

  protected updateStatusDraft(change: AssignmentStatusChange): void {
    this.statusDrafts.update((drafts) => ({
      ...drafts,
      [change.assignmentId]: change.isCompleted,
    }));
  }

  protected async updateStatus(change: AssignmentStatusChange): Promise<void> {
    const assignment = this.findAssignment(change.assignmentId);

    if (!assignment || assignment.isCompleted === change.isCompleted) {
      return;
    }

    if (change.isCompleted && assignment.startDate > getIsraelDateOnly()) {
      this.restoreStatusDraft(change.assignmentId);
      this.showBusinessRuleError('לא ניתן להשלים את המשימה לפני תאריך ההתחלה שלה.');
      return;
    }

    await this.executeAssignmentUpdate(
      change.assignmentId,
      this.assignmentService.updateStatus(change.assignmentId, {
        isCompleted: change.isCompleted,
      }),
      'סטטוס המשימה עודכן בהצלחה.',
    );
  }

  protected async archiveAssignment(assignment: Assignment): Promise<void> {
    await this.executeAssignmentUpdate(
      assignment.id,
      this.assignmentService.archive(assignment.id),
      'המשימה הועברה לארכיון.',
    );
  }

  protected async restoreAssignment(assignment: Assignment): Promise<void> {
    await this.executeAssignmentUpdate(
      assignment.id,
      this.assignmentService.restore(assignment.id),
      'המשימה שוחזרה מהארכיון.',
    );
  }

  protected async deleteAssignment(assignment: Assignment): Promise<void> {
    if (this.isAssignmentBusy(assignment.id)) {
      return;
    }

    const confirmed = await firstValueFrom(
      this.dialog
        .open<DeleteAssignmentDialogComponent, Assignment, boolean>(
          DeleteAssignmentDialogComponent,
          {
            data: assignment,
            width: 'min(28rem, calc(100vw - 2rem))',
            autoFocus: 'first-tabbable',
            restoreFocus: true,
          },
        )
        .afterClosed(),
    );

    if (!confirmed) {
      return;
    }

    this.markAssignmentBusy(assignment.id, true);

    try {
      await firstValueFrom(this.assignmentService.delete(assignment.id));
      this.showSuccess('המשימה נמחקה בהצלחה.');
      this.reloadAssignments();
    } catch (error: unknown) {
      this.showError(error);
    } finally {
      this.markAssignmentBusy(assignment.id, false);
    }
  }

  private connectAssignmentsStream(): void {
    this.assignmentsRequest$
      .pipe(
        tap(() => {
          this.isAssignmentsLoading.set(true);
          this.assignmentsLoadError.set(null);
        }),
        switchMap(({ filter }) =>
          this.assignmentService.getAll(filter).pipe(
            map((assignments): AssignmentsLoadResult => ({ assignments, error: null })),
            catchError((error: unknown) =>
              of<AssignmentsLoadResult>({
                assignments: null,
                error: this.getErrorMessage(error),
              }),
            ),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.isAssignmentsLoading.set(false);

        if (result.assignments) {
          this.assignments.set(result.assignments);
          this.statusDrafts.set(this.createStatusDrafts(result.assignments));
          return;
        }

        this.assignments.set([]);
        this.statusDrafts.set({});
        this.assignmentsLoadError.set(result.error);
      });
  }

  private connectTaskTypesStream(): void {
    this.taskTypesRequest$
      .pipe(
        tap(() => {
          this.isTaskTypesLoading.set(true);
          this.taskTypesLoadError.set(null);
        }),
        switchMap(() =>
          this.taskTypeService.getAll().pipe(
            map((taskTypes): TaskTypesLoadResult => ({ taskTypes, error: null })),
            catchError((error: unknown) =>
              of<TaskTypesLoadResult>({
                taskTypes: null,
                error: this.getErrorMessage(error),
              }),
            ),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.isTaskTypesLoading.set(false);

        if (result.taskTypes) {
          this.taskTypes.set(result.taskTypes);
          return;
        }

        this.taskTypes.set([]);
        this.taskTypesLoadError.set(result.error);
      });
  }

  private async executeAssignmentUpdate(
    assignmentId: number,
    request: Observable<Assignment>,
    successMessage: string,
  ): Promise<void> {
    if (this.isAssignmentBusy(assignmentId)) {
      return;
    }

    this.markAssignmentBusy(assignmentId, true);

    try {
      const updatedAssignment = await firstValueFrom(request);
      this.replaceAssignment(updatedAssignment);
      this.statusDrafts.update((drafts) => ({
        ...drafts,
        [updatedAssignment.id]: updatedAssignment.isCompleted,
      }));
      this.showSuccess(successMessage);
      this.reloadAssignments();
    } catch (error: unknown) {
      this.restoreStatusDraft(assignmentId);
      this.showError(error);
    } finally {
      this.markAssignmentBusy(assignmentId, false);
    }
  }

  private reloadAssignments(): void {
    this.assignmentsReloadVersion.update((version) => version + 1);
  }

  private findAssignment(assignmentId: number): Assignment | undefined {
    return this.assignments().find((assignment) => assignment.id === assignmentId);
  }

  private replaceAssignment(updatedAssignment: Assignment): void {
    this.assignments.update((assignments) =>
      assignments.map((assignment) =>
        assignment.id === updatedAssignment.id ? updatedAssignment : assignment,
      ),
    );
  }

  private restoreStatusDraft(assignmentId: number): void {
    const assignment = this.findAssignment(assignmentId);

    if (!assignment) {
      return;
    }

    this.statusDrafts.update((drafts) => ({
      ...drafts,
      [assignmentId]: assignment.isCompleted,
    }));
  }

  private createStatusDrafts(
    assignments: readonly Assignment[],
  ): Readonly<Record<number, boolean>> {
    const drafts: Record<number, boolean> = {};

    for (const assignment of assignments) {
      drafts[assignment.id] = assignment.isCompleted;
    }

    return drafts;
  }

  private isAssignmentBusy(assignmentId: number): boolean {
    return this.busyAssignmentIds().has(assignmentId);
  }

  private markAssignmentBusy(assignmentId: number, isBusy: boolean): void {
    this.busyAssignmentIds.update((current) => {
      const next = new Set(current);

      if (isBusy) {
        next.add(assignmentId);
      } else {
        next.delete(assignmentId);
      }

      return next;
    });
  }

  private showSuccess(message: string): void {
    this.snackBar.open(message, 'סגירה', {
      duration: 3500,
      horizontalPosition: 'start',
      panelClass: ['success-snackbar'],
      verticalPosition: 'bottom',
    });
  }

  private showError(error: unknown): void {
    this.snackBar.open(this.getErrorMessage(error), 'סגירה', {
      duration: 6000,
      horizontalPosition: 'start',
      panelClass: ['error-snackbar'],
      verticalPosition: 'bottom',
    });
  }

  private showBusinessRuleError(message: string): void {
    this.snackBar.open(message, 'סגירה', {
      duration: 6000,
      horizontalPosition: 'start',
      panelClass: ['error-snackbar'],
      verticalPosition: 'bottom',
    });
  }

  private getErrorMessage(error: unknown): string {
    return error instanceof ApiRequestError
      ? error.message
      : 'לא ניתן היה להשלים את הפעולה. נסו שוב.';
  }
}
