import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { SessionService } from './session.service';

export const identityInterceptor: HttpInterceptorFn = (req, next) => {
  const u = inject(SessionService).user();
  return next(req.clone({ setHeaders: { 'X-User-Id': u.id, 'X-Role': u.role } }));
};
