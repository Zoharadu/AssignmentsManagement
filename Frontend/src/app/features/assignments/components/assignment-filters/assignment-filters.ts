import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatCheckbox, MatCheckboxChange } from '@angular/material/checkbox';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatSelect, MatSelectChange } from '@angular/material/select';

import { AssignmentFilter } from '../../models/assignment.model';
import { getTaskTypeDisplayName, TaskType } from '../../models/task-type.model';

type CompletionFilterValue = 'all' | 'completed' | 'open';

@Component({
  selector: 'app-assignment-filters',
  imports: [MatButton, MatCheckbox, MatFormField, MatLabel, MatOption, MatSelect],
  templateUrl: './assignment-filters.html',
  styleUrl: './assignment-filters.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssignmentFiltersComponent {
  readonly taskTypes = input.required<readonly TaskType[]>();
  readonly filter = input.required<AssignmentFilter>();
  readonly displayedCount = input.required<number>();
  readonly disabled = input(false);
  readonly hasActiveFilters = input(false);

  readonly taskTypeChanged = output<number | null>();
  readonly completionChanged = output<boolean | null>();
  readonly includeArchivedChanged = output<boolean>();
  readonly resetRequested = output<void>();

  protected readonly completionFilterValue = computed<CompletionFilterValue>(() => {
    const isCompleted = this.filter().isCompleted;

    if (isCompleted === true) {
      return 'completed';
    }

    if (isCompleted === false) {
      return 'open';
    }

    return 'all';
  });

  protected readonly displayedCountLabel = computed(() => {
    const count = this.displayedCount();
    return count === 1 ? 'משימה אחת מוצגת' : `${count} משימות מוצגות`;
  });

  protected readonly getTaskTypeDisplayName = getTaskTypeDisplayName;

  protected onTaskTypeChange(event: MatSelectChange): void {
    const value: unknown = event.value;
    this.taskTypeChanged.emit(typeof value === 'number' ? value : null);
  }

  protected onCompletionChange(event: MatSelectChange): void {
    const value: unknown = event.value;

    if (value === 'completed') {
      this.completionChanged.emit(true);
      return;
    }

    if (value === 'open') {
      this.completionChanged.emit(false);
      return;
    }

    this.completionChanged.emit(null);
  }

  protected onIncludeArchivedChange(event: MatCheckboxChange): void {
    this.includeArchivedChanged.emit(event.checked);
  }
}
