import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatAnchor } from '@angular/material/button';
import { ActivatedRoute, RouterLink } from '@angular/router';

@Component({
  selector: 'app-assignment-editor-page',
  imports: [MatAnchor, RouterLink],
  templateUrl: './assignment-editor-page.html',
  styleUrl: './assignment-editor-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssignmentEditorPage {
  private readonly route = inject(ActivatedRoute);
  private readonly assignmentId = signal(this.route.snapshot.paramMap.get('id'));

  protected readonly isEditing = computed(() => this.assignmentId() !== null);
  protected readonly pageTitle = computed(() => (this.isEditing() ? 'עריכת משימה' : 'יצירת משימה'));
}
