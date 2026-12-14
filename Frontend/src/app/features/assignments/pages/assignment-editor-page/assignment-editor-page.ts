import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatAnchor } from '@angular/material/button';
import { DateAdapter, MAT_DATE_FORMATS, MAT_DATE_LOCALE } from '@angular/material/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { HebrewDatepickerIntl } from '../../../../core/localization/hebrew-datepicker-intl';
import {
  IsraeliDateAdapter,
  israeliDateFormats,
} from '../../../../core/localization/israeli-date-adapter';

@Component({
  selector: 'app-assignment-editor-page',
  imports: [MatAnchor, RouterLink],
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
  private readonly assignmentId = signal(this.route.snapshot.paramMap.get('id'));

  protected readonly isEditing = computed(() => this.assignmentId() !== null);
  protected readonly pageTitle = computed(() => (this.isEditing() ? 'עריכת משימה' : 'יצירת משימה'));
}
