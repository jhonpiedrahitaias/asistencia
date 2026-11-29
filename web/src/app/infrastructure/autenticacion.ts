import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Turno } from '../application/turno';

/** Agrega el token solo a las llamadas a nuestra API. */
export const autenticacion: HttpInterceptorFn = (peticion, siguiente) => {
  const token = inject(Turno).token();

  return siguiente(
    token && peticion.url.startsWith('/api/')
      ? peticion.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : peticion,
  );
};