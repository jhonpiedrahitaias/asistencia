import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { ListaSolicitudes } from './lista-solicitudes';
import { adaptadores } from '../infrastructure/proveedores';

const URL = '/api/v1/vuelos/AN8120/solicitudes-asistencia';
const SOLICITUD = {
  id: 'SA-1', codigoVuelo: 'AN8120', estado: 'CONFIRMADA', registradaEn: '2026-11-28T10:00:00-05:00',
  pasajero: { nombreCompleto: 'Liam', documentoEnmascarado: 'PA •••••7731' },
  codigoServicio: 'BLND', acompanante: false, observaciones: '',
};

describe('Actualización de la lista (evita repetir el incidente)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ListaSolicitudes>;
  const avanzar = (ms: number) => vi.advanceTimersByTimeAsync(ms);

  beforeEach(() => {
    vi.useFakeTimers();
    vi.spyOn(Math, 'random').mockReturnValue(0.5); // sin variación: esperas exactas
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), ...adaptadores] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ListaSolicitudes);
    fixture.componentRef.setInput('vuelo', 'AN8120');
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('no consulta mientras hay una consulta en curso y espera 5 s después de terminar', async () => {
    const primera = http.expectOne(URL);
    await avanzar(60_000);
    http.expectNone(URL);

    primera.flush({ elementos: [] });
    await avanzar(4_999);
    http.expectNone(URL);
    await avanzar(1);
    expect(http.match(URL).length).toBe(1);
  });

  it('ante fallos espera cada vez más (hasta 30 s) y conserva la última lista', async () => {
    http.expectOne(URL).flush({ elementos: [SOLICITUD] });
    await avanzar(5_000);

    for (const espera of [10_000, 20_000, 30_000, 30_000]) {
      http.expectOne(URL).error(new ProgressEvent('error'));
      await avanzar(espera - 1);
      http.expectNone(URL);
      await avanzar(1);
    }

    fixture.detectChanges();
    const pantalla = fixture.nativeElement as HTMLElement;
    expect(pantalla.textContent).toContain('SA-1');
    expect(pantalla.textContent).toContain('Sin conexión');
    expect(http.match(URL).length).toBe(1);
  });
});