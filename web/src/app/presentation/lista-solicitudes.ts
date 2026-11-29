import { DatePipe } from '@angular/common';
import { Component, inject, input, OnInit } from '@angular/core';
import { SeguimientoVuelo } from '../application/seguimiento-vuelo';

@Component({
  selector: 'app-lista-solicitudes',
  imports: [DatePipe],
  templateUrl: './lista-solicitudes.html',
  providers: [SeguimientoVuelo], // cada lista tiene su propio seguimiento
})
export class ListaSolicitudes implements OnInit {
  readonly vuelo = input.required<string>();

  private readonly seguimiento = inject(SeguimientoVuelo);

  protected readonly elementos = this.seguimiento.elementos;
  protected readonly actualizadaEn = this.seguimiento.actualizadaEn;
  protected readonly error = this.seguimiento.error;
  protected readonly pausada = this.seguimiento.pausada;
  protected readonly anuncio = this.seguimiento.anuncio;

  ngOnInit(): void {
    this.seguimiento.iniciar(this.vuelo());
  }

  actualizar(): void {
    this.seguimiento.actualizar();
  }

  protected alternarPausa(): void {
    this.seguimiento.alternarPausa();
  }
}