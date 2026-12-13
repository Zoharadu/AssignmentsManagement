import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../environments/environment';
import {
  Assignment,
  AssignmentFilter,
  CreateAssignmentRequest,
  UpdateAssignmentRequest,
  UpdateStatusRequest,
} from '../models/assignment.model';

@Injectable({ providedIn: 'root' })
export class AssignmentService {
  private readonly httpClient = inject(HttpClient);
  private readonly assignmentsUrl = `${environment.baseUrl}assignments`;

  getAll(filter: AssignmentFilter = {}): Observable<readonly Assignment[]> {
    return this.httpClient.get<readonly Assignment[]>(this.assignmentsUrl, {
      params: this.createFilterParams(filter),
    });
  }

  getById(id: number): Observable<Assignment> {
    return this.httpClient.get<Assignment>(`${this.assignmentsUrl}/${id}`);
  }

  getCompleted(includeArchived = false): Observable<readonly Assignment[]> {
    const params = new HttpParams().set('IncludeArchived', String(includeArchived));

    return this.httpClient.get<readonly Assignment[]>(`${this.assignmentsUrl}/completed`, {
      params,
    });
  }

  create(request: CreateAssignmentRequest): Observable<Assignment> {
    return this.httpClient.post<Assignment>(this.assignmentsUrl, request);
  }

  update(id: number, request: UpdateAssignmentRequest): Observable<Assignment> {
    return this.httpClient.put<Assignment>(`${this.assignmentsUrl}/${id}`, request);
  }

  updateStatus(id: number, request: UpdateStatusRequest): Observable<Assignment> {
    return this.httpClient.patch<Assignment>(`${this.assignmentsUrl}/${id}/status`, request);
  }

  archive(id: number): Observable<Assignment> {
    return this.httpClient.patch<Assignment>(`${this.assignmentsUrl}/${id}/archive`, null);
  }

  restore(id: number): Observable<Assignment> {
    return this.httpClient.patch<Assignment>(`${this.assignmentsUrl}/${id}/restore`, null);
  }

  delete(id: number): Observable<void> {
    return this.httpClient.delete<void>(`${this.assignmentsUrl}/${id}`);
  }

  private createFilterParams(filter: AssignmentFilter): HttpParams {
    let params = new HttpParams();

    if (filter.includeArchived !== undefined) {
      params = params.set('IncludeArchived', String(filter.includeArchived));
    }

    if (filter.taskTypeId !== undefined) {
      params = params.set('TaskTypeId', String(filter.taskTypeId));
    }

    if (filter.isCompleted !== undefined) {
      params = params.set('IsCompleted', String(filter.isCompleted));
    }

    return params;
  }
}
