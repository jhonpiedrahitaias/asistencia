import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import axe from 'axe-core';
import { App } from './app';
import { adaptadores } from './infrastructure/proveedores';

describe('Pantalla del agente', () => {
  async function abrir() {
    sessionStorage.clear();
    sessionStorage.setItem('asistencia.token', 'token-de-prueba');
    sessionStorage.setItem('asistencia.vuelo', 'AN8120');
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), ...adaptadores] });
    const fixture = TestBed.createComponent(App);
    document.body.appendChild(fixture.nativeElement);
    fixture.autoDetectChanges();
    await new Promise((resolver) => setTimeout(resolver));
    TestBed.inject(HttpTestingController)
      .expectOne('/api/v1/vuelos/AN8120/solicitudes-asistencia')
      .flush({
        elementos: [{
          id: 'SA-1', codigoVuelo: 'AN8120', estado: 'CONFIRMADA', registradaEn: '2026-11-28T10:00:00-05:00',
          pasajero: { nombreCompleto: "Liam O'Connor", documentoEnmascarado: 'PA •••••7731' },
          codigoServicio: 'BLND', acompanante: false, observaciones: 'Prefiere indicaciones verbales <sin perro guía>.',
        }],
      });
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('muestra las observaciones tal como se escribieron', async () => {
    const pantalla = await abrir();

    expect(pantalla.querySelector('.observaciones')!.textContent).toContain('<sin perro guía>');
    expect(pantalla.querySelector('.observaciones')!.children.length).toBe(0);
  });

  it('no tiene fallos de accesibilidad detectables con axe (WCAG 2.2 AA), también con errores visibles', async () => {
    const pantalla = await abrir();
    pantalla.querySelector<HTMLFormElement>('app-formulario-solicitud form')!
      .dispatchEvent(new Event('submit', { cancelable: true }));
    await new Promise((resolver) => setTimeout(resolver));

    const resultado = await axe.run(document.body, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false } }, // jsdom no calcula colores: se revisa en el navegador
    });

    expect(pantalla.querySelectorAll('.error').length).toBeGreaterThan(0);
    expect(resultado.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([]);
  });
});