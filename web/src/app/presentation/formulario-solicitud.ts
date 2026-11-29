import { Component, effect, inject, input, OnInit, output, signal } from '@angular/core';
import { FieldState, FieldTree, form, FormField, FormRoot, TreeValidationResult, validateTree } from '@angular/forms/signals';
import { RegistroSolicitud } from '../application/registro-solicitud';
import { FalloSolicitudes } from '../domain/fallo';
import { aEntrada, DatosFormulario, formularioVacio, SERVICIOS, TIPOS_DOCUMENTO } from '../domain/solicitud';
import { OBSERVACIONES_MAXIMO, validarSolicitud } from '../domain/validacion';

interface Aviso {
  tipo: 'exito' | 'info' | 'error';
  texto: string;
}

// Orden visual de los campos, con la misma ruta que usa la API en sus errores.
const CAMPOS = [
  'pasajero.nombres',
  'pasajero.apellidos',
  'pasajero.tipoDocumento',
  'pasajero.numeroDocumento',
  'codigoServicio',
  'acompanante',
  'observaciones',
] as const;

@Component({
  selector: 'app-formulario-solicitud',
  imports: [FormField, FormRoot],
  templateUrl: './formulario-solicitud.html',
})
export class FormularioSolicitud implements OnInit {
  readonly vuelo = input.required<string>();
  readonly registrada = output<void>();

  private readonly registro = inject(RegistroSolicitud);
  private listo = false;

  protected readonly servicios = SERVICIOS;
  protected readonly tipos = TIPOS_DOCUMENTO;
  protected readonly maximoObservaciones = OBSERVACIONES_MAXIMO;
  protected readonly aviso = signal<Aviso | null>(null);
  protected readonly datos = signal<DatosFormulario>(formularioVacio());

  protected readonly formulario = form(
    this.datos,
    (ruta) => {
      // Una sola fuente de reglas: la misma función que se compara con el servidor.
      validateTree(ruta, ({ value, fieldTreeOf }) => {
        const rutas = {
          'pasajero.nombres': ruta.pasajero.nombres,
          'pasajero.apellidos': ruta.pasajero.apellidos,
          'pasajero.tipoDocumento': ruta.pasajero.tipoDocumento,
          'pasajero.numeroDocumento': ruta.pasajero.numeroDocumento,
          codigoServicio: ruta.codigoServicio,
          acompanante: ruta.acompanante,
          observaciones: ruta.observaciones,
        };

        return validarSolicitud(aEntrada(value())).map((error) => ({
          kind: 'regla',
          message: error.mensaje,
          fieldTree: fieldTreeOf(rutas[error.campo as keyof typeof rutas]),
        }));
      });
    },
    {
      submission: {
        action: () => this.enviar(),
        onInvalid: () => this.enfocarPrimerError(),
      },
    },
  );

  constructor() {
    effect(() => {
      const datos = this.datos();
      if (this.listo) {
        this.registro.conservar(this.vuelo(), datos);
      }
    });
  }

  ngOnInit(): void {
    const borrador = this.registro.recuperar(this.vuelo());
    if (borrador) {
      this.datos.set(borrador);
      this.aviso.set({ tipo: 'info', texto: 'Recuperamos lo que había digitado. Revise y guarde.' });
    }
    this.listo = true;
  }

  protected conError(campo: FieldState<string>): boolean {
    return campo.touched() && campo.invalid();
  }

  protected mensaje(campo: FieldState<string>): string {
    return campo.errors()[0]?.message ?? '';
  }

  protected descartar(): void {
    this.formulario().reset(formularioVacio());
    this.registro.descartar(this.vuelo());
    this.aviso.set({ tipo: 'info', texto: 'Se descartó lo digitado.' });
  }

  // submit() de Signal Forms no admite dos envíos a la vez: pulsar Guardar de nuevo no duplica.
  private async enviar(): Promise<TreeValidationResult> {
    this.aviso.set(null);
    try {
      const creada = await this.registro.registrar(this.vuelo(), this.datos());
      this.formulario().reset(formularioVacio());
      const estado = creada.estado === 'CONFIRMADA' ? 'confirmada' : 'mejor esfuerzo (fuera del plazo de 48 h)';
      this.aviso.set({ tipo: 'exito', texto: `Solicitud ${creada.id} registrada: ${estado}.` });
      this.registrada.emit();

      return undefined;
    } catch (error) {
      return this.manejarError(error);
    }
  }

  private manejarError(error: unknown): TreeValidationResult {
    const fallo = error instanceof FalloSolicitudes ? error : null;

    if (fallo?.tipo === 'validacion') {
      this.aviso.set({ tipo: 'error', texto: 'Revise los campos marcados.' });
      const conocidos = fallo.campos.filter((c) => this.campo(c.campo));
      setTimeout(() => this.campo(conocidos[0]?.campo)?.().focusBoundControl());

      return conocidos.map((c) => ({ kind: 'api', message: c.mensaje, fieldTree: this.campo(c.campo)! }));
    }

    if (fallo?.tipo !== 'sinSesion') {
      this.aviso.set({
        tipo: 'error',
        texto:
          !fallo || fallo.tipo === 'incierto'
            ? 'No sabemos si la solicitud se guardó. Sus datos siguen aquí: puede reintentar sin duplicarla.'
            : fallo.message,
      });
    }

    return undefined;
  }

  private campo(nombre: string | undefined): FieldTree<string> | undefined {
    const f = this.formulario;
    const campos: Record<string, FieldTree<string>> = {
      'pasajero.nombres': f.pasajero.nombres,
      'pasajero.apellidos': f.pasajero.apellidos,
      'pasajero.tipoDocumento': f.pasajero.tipoDocumento,
      'pasajero.numeroDocumento': f.pasajero.numeroDocumento,
      codigoServicio: f.codigoServicio,
      acompanante: f.acompanante,
      observaciones: f.observaciones,
    };

    return nombre ? campos[nombre] : undefined;
  }

  private enfocarPrimerError(): void {
    const primero = CAMPOS.find((nombre) => this.campo(nombre)!().invalid());
    this.campo(primero)?.().focusBoundControl();
    this.aviso.set({ tipo: 'error', texto: 'Revise los campos marcados.' });
  }
}