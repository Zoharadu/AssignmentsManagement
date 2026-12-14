import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { By } from '@angular/platform-browser';
import { NEVER, of } from 'rxjs';

import { AssignmentFormComponent } from '../../components/assignment-form/assignment-form';
import { Assignment, CreateAssignmentRequest } from '../../models/assignment.model';
import { TaskType } from '../../models/task-type.model';
import { AssignmentService } from '../../services/assignment.service';
import { TaskTypeService } from '../../services/task-type.service';
import { AssignmentEditorPage } from './assignment-editor-page';

describe('AssignmentEditorPage', () => {
  const taskTypes: readonly TaskType[] = [{ id: 1, name: 'Personal' }];
  const assignment: Assignment = {
    id: 42,
    name: 'Existing assignment',
    startDate: '2026-12-14',
    endDate: null,
    taskTypeId: 1,
    taskTypeName: 'Personal',
    description: null,
    isCompleted: false,
    isRecurring: false,
    isArchived: false,
  };
  const request: CreateAssignmentRequest = {
    name: 'New assignment',
    startDate: '2026-12-15',
    taskTypeId: 1,
    description: null,
    isRecurring: false,
  };

  let routeId: string | null;
  let createAssignment: ReturnType<typeof vi.fn>;
  let getAssignmentById: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    routeId = null;
    createAssignment = vi.fn(() => NEVER);
    getAssignmentById = vi.fn(() => of(assignment));

    await TestBed.configureTestingModule({
      imports: [AssignmentEditorPage],
      providers: [
        {
          provide: ActivatedRoute,
          useFactory: () => ({
            snapshot: {
              paramMap: convertToParamMap(routeId === null ? {} : { id: routeId }),
            },
          }),
        },
        {
          provide: AssignmentService,
          useValue: {
            create: createAssignment,
            getById: getAssignmentById,
            update: vi.fn(() => NEVER),
          },
        },
        {
          provide: TaskTypeService,
          useValue: { getAll: vi.fn(() => of(taskTypes)) },
        },
        {
          provide: Router,
          useValue: { navigate: vi.fn(() => Promise.resolve(true)) },
        },
        {
          provide: MatSnackBar,
          useValue: { open: vi.fn() },
        },
      ],
    }).compileComponents();
  });

  it('loads the existing assignment for edit mode', () => {
    routeId = '42';
    const fixture = createPageFixture();
    const formComponent = getFormComponent(fixture);

    expect(getAssignmentById).toHaveBeenCalledWith(42);
    expect(formComponent.assignment()).toEqual(assignment);
  });

  it('prevents duplicate create requests while a save is in progress', () => {
    const fixture = createPageFixture();
    const formComponent = getFormComponent(fixture);

    formComponent.saveRequested.emit(request);
    formComponent.saveRequested.emit(request);

    expect(createAssignment).toHaveBeenCalledTimes(1);
    expect(createAssignment).toHaveBeenCalledWith(request);
  });

  function createPageFixture(): ComponentFixture<AssignmentEditorPage> {
    const fixture = TestBed.createComponent(AssignmentEditorPage);
    fixture.detectChanges();
    return fixture;
  }

  function getFormComponent(
    fixture: ComponentFixture<AssignmentEditorPage>,
  ): AssignmentFormComponent {
    return fixture.debugElement.query(By.directive(AssignmentFormComponent))
      .componentInstance as AssignmentFormComponent;
  }
});
