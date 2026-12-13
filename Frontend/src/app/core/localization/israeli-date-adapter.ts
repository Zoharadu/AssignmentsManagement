import { Injectable } from '@angular/core';
import { MatDateFormats, NativeDateAdapter } from '@angular/material/core';

const dateInputFormat = Object.freeze({ day: '2-digit', month: '2-digit', year: 'numeric' });

export const israeliDateFormats: MatDateFormats = {
  parse: {
    dateInput: dateInputFormat,
  },
  display: {
    dateInput: dateInputFormat,
    monthYearLabel: { month: 'long', year: 'numeric' },
    dateA11yLabel: { day: 'numeric', month: 'long', year: 'numeric' },
    monthYearA11yLabel: { month: 'long', year: 'numeric' },
  },
};

@Injectable()
export class IsraeliDateAdapter extends NativeDateAdapter {
  override parse(value: unknown): Date | null {
    if (value === null || value === undefined || value === '') {
      return null;
    }

    if (this.isDateInstance(value)) {
      return this.isValid(value) ? this.clone(value) : this.invalid();
    }

    if (typeof value === 'number') {
      return super.parse(value);
    }

    if (typeof value !== 'string') {
      return this.invalid();
    }

    const match = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(value.trim());

    if (!match) {
      return this.invalid();
    }

    const day = Number(match[1]);
    const month = Number(match[2]) - 1;
    const year = Number(match[3]);
    const date = new Date(0);

    date.setHours(0, 0, 0, 0);
    date.setFullYear(year, month, day);

    return date.getFullYear() === year && date.getMonth() === month && date.getDate() === day
      ? date
      : this.invalid();
  }

  override format(date: Date, displayFormat: object): string {
    if (!this.isValid(date)) {
      throw new Error('לא ניתן להציג תאריך שאינו תקין.');
    }

    if (displayFormat === dateInputFormat) {
      const day = String(this.getDate(date)).padStart(2, '0');
      const month = String(this.getMonth(date) + 1).padStart(2, '0');
      const year = String(this.getYear(date)).padStart(4, '0');
      return `${day}/${month}/${year}`;
    }

    return super.format(date, displayFormat);
  }
}
