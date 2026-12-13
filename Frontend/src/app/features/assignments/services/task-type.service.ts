import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../environments/environment';
import { TaskType } from '../models/task-type.model';

@Injectable({ providedIn: 'root' })
export class TaskTypeService {
  private readonly httpClient = inject(HttpClient);
  private readonly taskTypesUrl = `${environment.baseUrl}task-types`;

  getAll(): Observable<readonly TaskType[]> {
    return this.httpClient.get<readonly TaskType[]>(this.taskTypesUrl);
  }
}
