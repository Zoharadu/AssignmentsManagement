import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: 'assignments/completed',
    title: 'משימות שהושלמו | מערכת ניהול משימות',
    loadComponent: () =>
      import(
        './features/assignments/pages/completed-assignments-page/completed-assignments-page'
      ).then((component) => component.CompletedAssignmentsPage),
  },
  {
    path: 'assignments',
    title: 'משימות | מערכת ניהול משימות',
    loadComponent: () =>
      import('./features/assignments/pages/assignment-list-page/assignment-list-page').then(
        (component) => component.AssignmentsPageComponent,
      ),
  },
  {
    path: 'assignments/new',
    title: 'משימה חדשה | מערכת ניהול משימות',
    loadComponent: () =>
      import('./features/assignments/pages/assignment-editor-page/assignment-editor-page').then(
        (component) => component.AssignmentEditorPage,
      ),
  },
  {
    path: 'assignments/:id/edit',
    title: 'עריכת משימה | מערכת ניהול משימות',
    loadComponent: () =>
      import('./features/assignments/pages/assignment-editor-page/assignment-editor-page').then(
        (component) => component.AssignmentEditorPage,
      ),
  },
  { path: '', pathMatch: 'full', redirectTo: 'assignments' },
  { path: '**', redirectTo: 'assignments' },
];
