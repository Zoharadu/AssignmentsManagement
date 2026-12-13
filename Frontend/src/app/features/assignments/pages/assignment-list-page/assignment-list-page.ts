import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatAnchor } from '@angular/material/button';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-assignment-list-page',
  imports: [MatAnchor, NgOptimizedImage, RouterLink],
  templateUrl: './assignment-list-page.html',
  styleUrl: './assignment-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssignmentListPage {}
