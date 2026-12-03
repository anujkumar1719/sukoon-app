import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const isAdminContext = router.url.startsWith('/admin');
  const session = isAdminContext
    ? authService.getAdminSession()
    : authService.getUserSession();

  const authReq = session?.token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${session.token}` } })
    : req;

  return next(authReq).pipe(
    catchError((err) => {
      if (err.status === 401) {
        if (isAdminContext) {
          authService.logoutAdmin();
          router.navigate(['/admin/login']);
        } else {
          authService.logoutUser();
          router.navigate(['/login']);
        }
      }
      return throwError(() => err);
    })
  );
};