import casos from '../../../../contratos/casos-validacion.json';
import { validarSolicitud } from './validacion';

describe('Validación igual a la del servidor (contratos/casos-validacion.json)', () => {
  it.each(casos.casos)('$nombre', ({ solicitud, camposConError }) => {
    const campos = validarSolicitud(solicitud).map((error) => error.campo);

    expect(campos.sort()).toEqual([...camposConError].sort());
  });
});