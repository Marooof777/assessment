import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from './session.service';

export const staffGuard: CanActivateFn = () =>
  inject(SessionService).isStaff() || inject(Router).createUrlTree(['/my-claims']);
export const claimantGuard: CanActivateFn = () =>
  !inject(SessionService).isStaff() || inject(Router).createUrlTree(['/staff/queue']);
