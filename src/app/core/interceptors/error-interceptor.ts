import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

/** Texto legible para una petición fallida, en el idioma del producto.
 *  El backend usa ProblemDetails / DomainException (RFC 9457). */
export function describeHttpError(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;

  const body = error.error as
    | { title?: string; detail?: string; message?: string; errors?: Record<string, string[]> }
    | string
    | null;

  if (typeof body === 'string' && body.trim() && !body.trim().startsWith('<')) {
    return body.trim();
  }
  if (body && typeof body === 'object') {
    if (body.errors) {
      const first = Object.values(body.errors).flat().filter(Boolean)[0];
      if (first) return first;
    }
    const named = body.detail || body.message || body.title;
    if (named) return named;
  }

  switch (error.status) {
    case 0:
      return 'No hay conexión con el servidor. Verificá que la API esté disponible en el puerto 5080.';
    case 400:
      return 'Los datos enviados no son válidos. Revisá el formulario.';
    case 401:
      return 'Tu sesión no es válida. Iniciá sesión de nuevo.';
    case 403:
      return 'Tu rol no tiene permiso para esta operación.';
    case 404:
      return 'El registro solicitado ya no existe.';
    case 409:
      return 'La operación entra en conflicto con el estado actual. No la reintentés: cambiá la petición.';
    default:
      return error.status >= 500
        ? 'El servidor respondió con un error. Probá de nuevo en unos momentos.'
        : fallback;
  }
}

/** Convierte una sesión caducada o rechazada en un logout limpio en lugar de
 *  dejar que cada pantalla falle por su cuenta. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const isAuthCall =
        req.url.includes('/auth/login') ||
        req.url.includes('/auth/register') ||
        req.url.includes('/auth/logout');
      if (error.status === 401 && !isAuthCall && auth.getToken()) {
        toast.info('Tu sesión expiró. Iniciá sesión de nuevo.');
        auth.logoutAndRedirect(router.url);
      }
      return throwError(() => error);
    }),
  );
};
