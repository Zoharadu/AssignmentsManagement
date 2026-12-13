export interface TaskType {
  id: number;
  name: string;
}

const taskTypeDisplayNames: Readonly<Record<string, string>> = {
  Personal: 'אישית',
  Work: 'עבודה',
  Study: 'לימודים',
};

export function getTaskTypeDisplayName(taskTypeName: string): string {
  return taskTypeDisplayNames[taskTypeName] ?? 'סוג משימה';
}
