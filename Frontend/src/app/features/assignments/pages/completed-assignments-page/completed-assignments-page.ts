import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatCheckbox, MatCheckboxChange } from '@angular/material/checkbox';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { ApiRequestError } from '../../../../core/models/api-error.model';
import { AssignmentsTableComponent } from '../../components/assignments-table/assignments-table';
import { Assignment } from '../../models/assignment.model';
import { AssignmentService } from '../../services/assignment.service';

@Component({
  selector: 'app-completed-assignments-page',
  imports: [AssignmentsTableComponent, MatButton, MatCheckbox, MatProgressBar, RouterLink],
  templateUrl: './completed-assignments-page.html',
  styleUrl: './completed-assignments-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CompletedAssignmentsPage {
  private readonly assignmentService = inject(AssignmentService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly assignments = signal<readonly Assignment[]>([]);
  protected readonly includeArchived = signal(false);
  protected readonly isLoading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busyAssignmentIds: ReadonlySet<number> = new Set<number>();
  protected readonly statusDrafts = computed<Readonly<Record<number, boolean>>>(() => {
    const drafts: Record<number, boolean> = {};

    for (const assignment of this.assignments()) {
      drafts[assignment.id] = assignment.isCompleted;
    }

    return drafts;
  });
  protected readonly displayedCountLabel = computed(() => {
    const count = this.assignments().length;
    return count === 1 ? 'משימה אחת מוצגת' : `${count} משימות מוצגות`;
  });

  constructor() {
    void this.loadAssignments();
  }

  protected onIncludeArchivedChange(event: MatCheckboxChange): void {
    this.includeArchived.set(event.checked);
    void this.loadAssignments();
  }

  protected retryLoad(): void {
    void this.loadAssignments();
  }

  private async loadAssignments(): Promise<void> {
    this.isLoading.set(true);
    this.loadError.set(null);

    try {
      const assignments = await firstValueFrom(
        this.assignmentService.getCompleted(this.includeArchived()),
      );
      this.assignments.set(assignments);
    } catch (error: unknown) {
      const message =
        error instanceof ApiRequestError
          ? error.message
          : 'לא ניתן היה לטעון את המשימות שהושלמו. נסו שוב.';

      this.assignments.set([]);
      this.loadError.set(message);
      this.snackBar.open(message, 'סגירה', {
        duration: 6000,
        horizontalPosition: 'start',
        panelClass: ['error-snackbar'],
        verticalPosition: 'bottom',
      });
    } finally {
      this.isLoading.set(false);
    }
  }
}
