import { Component, inject } from '@angular/core';
import { Turno } from './application/turno';
import { FormularioSolicitud } from './presentation/formulario-solicitud';
import { ListaSolicitudes } from './presentation/lista-solicitudes';

@Component({
  selector: 'app-root',
  imports: [FormularioSolicitud, ListaSolicitudes],
  templateUrl: './app.html',
})
export class App {
  protected readonly turno = inject(Turno);

  protected iniciarTurno(evento: Event, campo: HTMLInputElement): void {
    evento.preventDefault();
    const token = campo.value.trim();
    if (token) {
      this.turno.iniciar(token);
      campo.value = '';
    }
  }

  protected consultar(evento: Event, campo: HTMLInputElement): void {
    evento.preventDefault();
    const codigo = campo.value.trim().toUpperCase();
    if (codigo) {
      this.turno.consultar(codigo);
    }
  }
}