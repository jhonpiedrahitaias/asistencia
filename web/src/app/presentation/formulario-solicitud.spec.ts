import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormularioSolicitud } from './formulario-solicitud';
import { adaptadores } from '../infrastructure/proveedores';

const URL = '/api/v1/vuelos/AN8120/solicitudes-asistencia';
// Con una petición pendiente whenStable() no termina: se espera un ciclo.
const ciclo = () => new Promise((resolver) => setTimeout(resolver));

describe('FormularioSolicitud', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), ...adaptadores] });
    http = TestBed.inject(HttpTestingController);
  });

  async function crear() {
    const fixture = TestBed.createComponent(FormularioSolicitud);
    fixture.componentRef.setInput('vuelo', 'AN8120');
    await fixture.whenStable();
    return fixture;
  }

  const control = (fixture: ComponentFixture<unknown>, id: string) =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(`#${id}`)!;
  const texto = (fixture: ComponentFixture<unknown>) => (fixture.nativeElement as HTMLElement).textContent ?? '';

  function escribir(fixture: ComponentFixture<unknown>, id: string, valor: string) {
    const elemento = control(fixture, id);
    elemento.value = valor;
    elemento.dispatchEvent(new Event('input'));
    elemento.dispatchEvent(new Event('change'));
  }

  async function llenar(fixture: ComponentFixture<unknown>) {
    escribir(fixture, 'nombres', 'Liam');
    escribir(fixture, 'apellidos', "O'Connor");
    escribir(fixture, 'tipoDocumento', 'PA');
    escribir(fixture, 'numeroDocumento', 'XK4827731');
    escribir(fixture, 'codigoServicio', 'BLND');
    control(fixture, 'acompanante-no').click();
    escribir(fixture, 'observaciones', 'Prefiere indicaciones verbales <sin perro guía>.');
    await fixture.whenStable();
  }

  // Tras responder la API: deja que termine el envío y se actualice la pantalla.
  async function asentar(fixture: ComponentFixture<unknown>) {
    await ciclo();
    await fixture.whenStable();
  }

  async function guardar(fixture: ComponentFixture<unknown>) {
    (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await ciclo();
  }

  it('conserva lo digitado al recargar la pestaña', async () => {
    const antes = await crear();
    await llenar(antes);
    antes.destroy();

    const despues = await crear();

    expect(control(despues, 'nombres').value).toBe('Liam');
    expect(control(despues, 'numeroDocumento').value).toBe('XK4827731');
    expect(texto(despues)).toContain('Recuperamos lo que había digitado');
  });

  it('no envía datos inválidos y lleva el foco al primer error', async () => {
    const fixture = await crear();

    await guardar(fixture);
    await fixture.whenStable();

    http.expectNone(URL);
    expect(control(fixture, 'nombres').getAttribute('aria-invalid')).toBe('true');
    expect(document.activeElement?.id).toBe('nombres');
  });

  it('si la red falla conserva los datos y permite reintentar', async () => {
    const fixture = await crear();
    await llenar(fixture);

    await guardar(fixture);
    await guardar(fixture); // segundo clic mientras se envía: no sale otra petición
    http.expectOne(URL).error(new ProgressEvent('error'));
    await asentar(fixture);

    expect(texto(fixture)).toContain('No sabemos si la solicitud se guardó');
    expect(control(fixture, 'nombres').value).toBe('Liam');
    expect(sessionStorage.getItem('asistencia.borrador.AN8120')).toContain('XK4827731');
  });

  it('muestra junto a su campo los errores de la API', async () => {
    const fixture = await crear();
    await llenar(fixture);

    await guardar(fixture);
    http.expectOne(URL).flush(
      { codigo: 'VALIDACION', mensaje: 'Revisa', campos: [{ campo: 'pasajero.numeroDocumento', mensaje: 'Documento rechazado.' }] },
      { status: 400, statusText: 'Bad Request' },
    );
    await asentar(fixture);

    const numero = control(fixture, 'numeroDocumento');
    expect(numero.getAttribute('aria-describedby')).toBe('numeroDocumento-error');
    expect(control(fixture, 'numeroDocumento-error').textContent).toContain('Documento rechazado.');
  });

  it('al registrar envía el contrato, borra el borrador y limpia el formulario', async () => {
    const fixture = await crear();
    await llenar(fixture);

    await guardar(fixture);
    const peticion = http.expectOne(URL);
    expect(peticion.request.body.acompanante).toBe(false);
    peticion.flush({ id: 'SA-1', estado: 'CONFIRMADA' }, { status: 201, statusText: 'Created' });
    await asentar(fixture);

    expect(texto(fixture)).toContain('Solicitud SA-1 registrada');
    expect(control(fixture, 'nombres').value).toBe('');
    expect(sessionStorage.getItem('asistencia.borrador.AN8120')).toBeNull();
  });
});