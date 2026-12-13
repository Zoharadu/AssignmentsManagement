import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeHe from '@angular/common/locales/he';
import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { DateAdapter, MAT_DATE_FORMATS, MAT_DATE_LOCALE } from '@angular/material/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';
import { provideRouter } from '@angular/router';

import { apiErrorInterceptor } from './core/interceptors/api-error.interceptor';
import { HebrewDatepickerIntl } from './core/localization/hebrew-datepicker-intl';
import { IsraeliDateAdapter, israeliDateFormats } from './core/localization/israeli-date-adapter';
import { routes } from './app.routes';

registerLocaleData(localeHe);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([apiErrorInterceptor])),
    provideRouter(routes),
    { provide: LOCALE_ID, useValue: 'he-IL' },
    { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { dateFormat: 'dd/MM/yyyy' } },
    { provide: MAT_DATE_LOCALE, useValue: 'he-IL' },
    { provide: MAT_DATE_FORMATS, useValue: israeliDateFormats },
    { provide: DateAdapter, useClass: IsraeliDateAdapter },
    { provide: MatDatepickerIntl, useClass: HebrewDatepickerIntl },
  ],
};
