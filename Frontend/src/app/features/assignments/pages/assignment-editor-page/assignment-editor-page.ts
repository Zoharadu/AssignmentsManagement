import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatAnchor, MatButton } from '@angular/material/button';
import { DateAdapter, MAT_DATE_FORMATS, MAT_DATE_LOCALE } from '@angular/material/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, forkJoin, of } from 'rxjs';

import { HebrewDatepickerIntl } from '../../../../core/localization/hebrew-datepicker-intl';
import {
  IsraeliDateAdapter,
  israeliDateFormats,
} from '../../../../core/localization/israeli-date-adapter';
import { ApiRequestError } from '../../../../core/models/api-error.model';
import { AssignmentFormComponent } from '../../components/assignment-form/assignment-form';
import { Assignment, CreateAssignmentRequest } from '../../models/assignment.model';
import { TaskType } from '../../models/task-type.model';
import { AssignmentService } from '../../services/assignment.service';
import { TaskTypeService } from '../../services/task-type.service';

interface EditorPageData {
  assignment: Assignment | null;
  taskTypes: readonly TaskType[];
}

@Component({
  selector: 'app-assignment-editor-page',
  imports: [AssignmentFormComponent, MatAnchor, MatButton, MatProgressSpinner, RouterLink],
  templateUrl: './assignment-editor-page.html',
  styleUrl: './assignment-editor-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    { provide: MAT_DATE_LOCALE, useValue: 'he-IL' },
    { provide: MAT_DATE_FORMATS, useValue: israeliDateFormats },
    { provide: DateAdapter, useClass: IsraeliDateAdapter },
    { provide: MatDatepickerIntl, useClass: HebrewDatepickerIntl },
  ],
})
export class AssignmentEditorPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly assignmentService = inject(AssignmentService);
  private readonly taskTypeService = inject(TaskTypeService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  private readonly routeAssignmentId = this.route.snapshot.paramMap.get('id');
  private readonly assignmentId = this.parseAssignmentId(this.routeAssignmentId);

  protected readonly assignment = signal<Assignment | null>(null);
  protected readonly taskTypes = signal<readonly TaskType[]>([]);
  protected readonly isLoading = signal(true);
  protected readonly isSaving = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saveError = signal<string | null>(null);

  protected readonly isEditing = computed(() => this.routeAssignmentId !== null);
  protected readonly pageTitle = computed(() =>
    this.isEditing() ? 'עריכת משימה' : 'יצירת משימה חדשה',
  );
  protected readonly hasInvalidRouteId = computed(
    () => this.isEditing() && this.assignmentId === null,
  );

  constructor() {
    this.loadPageData();
  }

  protected retryLoad(): void {
    this.loadPageData();
  }

  protected save(request: CreateAssignmentRequest): void {
    if (this.isSaving() || this.isLoading() || this.hasInvalidRouteId()) {
      return;
    }

    const saveRequest = this.createSaveRequest(request);

    if (!saveRequest) {
      return;
    }

    this.isSaving.set(true);
    this.saveError.set(null);

    saveRequest.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.showSuccess(this.isEditing() ? 'השינויים נשמרו בהצלחה.' : 'המשימה נוצרה בהצלחה.');
        void this.router.navigate(['/assignments']);
      },
      error: (error: unknown) => {
        this.isSaving.set(false);
        const message = this.getErrorMessage(error, 'save');
        this.saveError.set(message);
        this.showError(message);
      },
    });
  }

  protected cancel(): void {
    if (!this.isSaving()) {
      void this.router.navigate(['/assignments']);
    }
  }

  private loadPageData(): void {
    if (this.hasInvalidRouteId()) {
      this.isLoading.set(false);
      this.loadError.set('כתובת המשימה אינה תקינה.');
      return;
    }

    this.isLoading.set(true);
    this.loadError.set(null);
    this.saveError.set(null);

    const assignmentRequest: Observable<Assignment | null> =
      this.assignmentId === null ? of(null) : this.assignmentService.getById(this.assignmentId);

    forkJoin({
      assignment: assignmentRequest,
      taskTypes: this.taskTypeService.getAll(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data: EditorPageData) => {
          this.isLoading.set(false);

          if (data.taskTypes.length === 0) {
            this.loadError.set('לא נמצאו סוגי משימות זמינים.');
            return;
          }

          this.assignment.set(data.assignment);
          this.taskTypes.set(data.taskTypes);
        },
        error: (error: unknown) => {
          this.isLoading.set(false);
          this.loadError.set(this.getErrorMessage(error, 'load'));
        },
      });
  }

  private createSaveRequest(request: CreateAssignmentRequest): Observable<Assignment> | null {
    if (!this.isEditing()) {
      return this.assignmentService.create(request);
    }

    return this.assignmentId === null
      ? null
      : this.assignmentService.update(this.assignmentId, request);
  }

  private parseAssignmentId(value: string | null): number | null {
    if (value === null || !/^\d+$/.test(value)) {
      return null;
    }

    const id = Number(value);
    return Number.isSafeInteger(id) && id > 0 ? id : null;
  }

  private getErrorMessage(error: unknown, context: 'load' | 'save'): string {
    if (error instanceof ApiRequestError) {
      if (error.status === 404 && this.isEditing()) {
        return 'המשימה המבוקשת לא נמצאה.';
      }

      return error.message;
    }

    return context === 'load'
      ? 'לא ניתן היה לטעון את פרטי המשימה. נסו שוב.'
      : 'לא ניתן היה לשמור את המשימה. נסו שוב.';
  }

  private showSuccess(message: string): void {
    this.snackBar.open(message, 'סגירה', {
      duration: 3500,
      horizontalPosition: 'start',
      panelClass: ['success-snackbar'],
      verticalPosition: 'bottom',
    });
  }

  private showError(message: string): void {
    this.snackBar.open(message, 'סגירה', {
      duration: 6000,
      horizontalPosition: 'start',
      panelClass: ['error-snackbar'],
      verticalPosition: 'bottom',
    });
  }
}
