export type DateOnlyString = string;
export type UtcDateTimeString = string;

export interface Assignment {
  id: number;
  name: string;
  startDate: DateOnlyString;
  endDate: UtcDateTimeString | null;
  taskTypeId: number;
  taskTypeName: string;
  description: string | null;
  isCompleted: boolean;
  isRecurring: boolean;
  isArchived: boolean;
}

export interface CreateAssignmentRequest {
  name: string;
  startDate: DateOnlyString;
  taskTypeId: number;
  description?: string | null;
  isRecurring: boolean;
}

export interface UpdateAssignmentRequest {
  name: string;
  startDate: DateOnlyString;
  taskTypeId: number;
  description?: string | null;
  isRecurring: boolean;
}

export interface UpdateStatusRequest {
  isCompleted: boolean;
}

export interface AssignmentFilter {
  includeArchived?: boolean;
  taskTypeId?: number;
  isCompleted?: boolean;
}
