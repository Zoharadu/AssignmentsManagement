import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../environments/environment';
import { Assignment } from '../models/assignment.model';
import { AssignmentService } from './assignment.service';

describe('AssignmentService', () => {
  let service: AssignmentService;
  let httpTestingController: HttpTestingController;

  const assignment: Assignment = {
    id: 42,
    name: 'Integration test assignment',
    startDate: '2026-12-14',
    endDate: null,
    taskTypeId: 1,
    taskTypeName: 'Personal',
    description: null,
    isCompleted: false,
    isRecurring: false,
    isArchived: false,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AssignmentService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('getAll sends every filter including false boolean values', () => {
    service
      .getAll({ includeArchived: true, taskTypeId: 2, isCompleted: false })
      .subscribe((assignments) => expect(assignments).toEqual([assignment]));

    const request = httpTestingController.expectOne(
      (candidate) => candidate.url === `${environment.baseUrl}assignments`,
    );

    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('IncludeArchived')).toBe('true');
    expect(request.request.params.get('TaskTypeId')).toBe('2');
    expect(request.request.params.get('IsCompleted')).toBe('false');
    request.flush([assignment]);
  });

  it('getCompleted sends GET to the protected completed assignments endpoint', () => {
    service
      .getCompleted(true)
      .subscribe((assignments) => expect(assignments).toEqual([{ ...assignment, isCompleted: true }]));

    const request = httpTestingController.expectOne(
      (candidate) => candidate.url === `${environment.baseUrl}assignments/completed`,
    );

    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('IncludeArchived')).toBe('true');
    request.flush([{ ...assignment, isCompleted: true }]);
  });

  it('updateStatus sends the assignment ID and requested boolean value', () => {
    service.updateStatus(42, { isCompleted: true }).subscribe();

    const request = httpTestingController.expectOne(`${environment.baseUrl}assignments/42/status`);

    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({ isCompleted: true });
    request.flush({ ...assignment, isCompleted: true, endDate: '2026-12-14T07:00:00Z' });
  });

  it('archive sends PATCH to the archive endpoint', () => {
    service.archive(42).subscribe();

    const request = httpTestingController.expectOne(`${environment.baseUrl}assignments/42/archive`);

    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toBeNull();
    request.flush({ ...assignment, isArchived: true });
  });

  it('restore sends PATCH to the restore endpoint', () => {
    service.restore(42).subscribe();

    const request = httpTestingController.expectOne(`${environment.baseUrl}assignments/42/restore`);

    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toBeNull();
    request.flush(assignment);
  });
});
