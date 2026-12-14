import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';

import { Assignment } from '../../models/assignment.model';

@Component({
  selector: 'app-delete-assignment-dialog',
  imports: [MatButton, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle],
  templateUrl: './delete-assignment-dialog.html',
  styleUrl: './delete-assignment-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DeleteAssignmentDialogComponent {
  protected readonly assignment = inject<Assignment>(MAT_DIALOG_DATA);
}
