import { Injectable } from '@angular/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';

@Injectable()
export class HebrewDatepickerIntl extends MatDatepickerIntl {
  override calendarLabel = 'לוח שנה';
  override openCalendarLabel = 'פתיחת לוח שנה';
  override closeCalendarLabel = 'סגירת לוח שנה';
  override prevMonthLabel = 'החודש הקודם';
  override nextMonthLabel = 'החודש הבא';
  override prevYearLabel = 'השנה הקודמת';
  override nextYearLabel = 'השנה הבאה';
  override prevMultiYearLabel = 'עשרים וארבע השנים הקודמות';
  override nextMultiYearLabel = 'עשרים וארבע השנים הבאות';
  override switchToMonthViewLabel = 'מעבר לתצוגת חודשים';
  override switchToMultiYearViewLabel = 'מעבר לבחירת שנה וחודש';
  override startDateLabel = 'תאריך התחלה';
  override endDateLabel = 'תאריך סיום';
  override comparisonDateLabel = 'תאריך להשוואה';

  override formatYearRange(start: string, end: string): string {
    return `${start}–${end}`;
  }

  override formatYearRangeLabel(start: string, end: string): string {
    return `משנת ${start} עד שנת ${end}`;
  }
}
