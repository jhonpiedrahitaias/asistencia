import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { autenticacion } from './infrastructure/autenticacion';
import { adaptadores } from './infrastructure/proveedores';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([autenticacion])),
    ...adaptadores,
  ],
};