import { inject } from '@angular/core';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { SessionService } from './session.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(SessionService);
  if (!request.url.startsWith('/Alunos')) return next(request);
  const token = session.token();
  if (!token) return next(request);
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status !== 401) return throwError(() => error);
      return from(session.refresh()).pipe(switchMap((refreshed) => {
        const nextToken = session.token();
        return refreshed && nextToken
          ? next(request.clone({ setHeaders: { Authorization: `Bearer ${nextToken}` } }))
          : throwError(() => error);
      }));
    }),
  );
};
