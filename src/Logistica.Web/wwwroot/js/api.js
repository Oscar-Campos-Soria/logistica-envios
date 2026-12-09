// Acceso a la API local. Las respuestas de error llegan como ProblemDetails
// ({ status, title, detail, tipo, estructura }) y se lanzan como ErrorApi.

export class ErrorApi extends Error {
  constructor(problema) {
    super(problema.detail || problema.title || 'Error desconocido');
    this.problema = problema;
  }
}

async function solicitar(metodo, ruta, cuerpo) {
  const opciones = { method: metodo, headers: {} };
  if (cuerpo !== undefined) {
    opciones.headers['Content-Type'] = 'application/json';
    opciones.body = JSON.stringify(cuerpo);
  }

  let respuesta;
  try {
    respuesta = await fetch(ruta, opciones);
  } catch {
    throw new ErrorApi({ title: 'SinConexion', tipo: 'SinConexion', detail: 'El servidor local no responde. ¿Sigue corriendo dotnet run?' });
  }

  const esJson = (respuesta.headers.get('content-type') || '').includes('json');
  const datos = esJson ? await respuesta.json() : null;
  if (!respuesta.ok) {
    throw new ErrorApi(datos || { status: respuesta.status, title: `HTTP ${respuesta.status}` });
  }

  return respuesta.status === 204 ? true : datos; // 204 (baja sin cuerpo): exito
}

export const api = {
  sesion: () => solicitar('GET', '/api/sesion'),
  reiniciar: (semilla, buffer) => solicitar('POST', '/api/sesion/reiniciar', { semilla, buffer }),
  dashboard: () => solicitar('GET', '/api/dashboard'),
  despacho: () => solicitar('GET', '/api/despacho'),
  generar: (cantidad) => solicitar('POST', '/api/despacho/generar', { cantidad }),
  procesar: () => solicitar('POST', '/api/despacho/procesar'),
  despachar: () => solicitar('POST', '/api/despacho/despachar'),
  cancelar: (folio) => solicitar('POST', `/api/despacho/cancelar/${encodeURIComponent(folio)}`),
  auditoria: () => solicitar('GET', '/api/auditoria'),
  deshacer: () => solicitar('POST', '/api/auditoria/deshacer'),
  rehacer: () => solicitar('POST', '/api/auditoria/rehacer'),
  red: () => solicitar('GET', '/api/red'),
  calcularRuta: (origen, destino) => solicitar('POST', '/api/rutas/calcular', { origen, destino }),
  flota: () => solicitar('GET', '/api/flota'),
  asignar: () => solicitar('POST', '/api/flota/asignar'),
  recorrido: (placa) => solicitar('GET', `/api/flota/${encodeURIComponent(placa)}/recorrido`),
  iniciarRuta: (placa) => solicitar('POST', `/api/flota/${encodeURIComponent(placa)}/iniciar-ruta`),
  finalizarRuta: (placa) => solicitar('POST', `/api/flota/${encodeURIComponent(placa)}/finalizar-ruta`),
  entregar: (folio) => solicitar('POST', `/api/reparto/entregar/${encodeURIComponent(folio)}`),
  entregaFallida: (folio, motivo) => solicitar('POST', `/api/reparto/fallida/${encodeURIComponent(folio)}`, { motivo }),
  clientes: () => solicitar('GET', '/api/clientes'),
  crearCliente: (nombre, domicilio) => solicitar('POST', '/api/clientes', { nombre, domicilio }),
  actualizarCliente: (id, nombre, domicilio) => solicitar('PUT', `/api/clientes/${encodeURIComponent(id)}`, { nombre, domicilio }),
  eliminarCliente: (id) => solicitar('DELETE', `/api/clientes/${encodeURIComponent(id)}`),
  pedidos: (filtros = {}) => {
    const q = new URLSearchParams(Object.entries(filtros).filter(([, v]) => v));
    return solicitar('GET', `/api/pedidos${q.toString() ? `?${q}` : ''}`);
  },
  pedido: (folio) => solicitar('GET', `/api/pedidos/${encodeURIComponent(folio)}`),
  crearPedido: (clienteId, paquetes) => solicitar('POST', '/api/pedidos', { clienteId, paquetes }),
  cancelarPedido: (folio) => solicitar('POST', `/api/pedidos/${encodeURIComponent(folio)}/cancelar`),
  guia: (guia) => solicitar('GET', `/api/guias/${encodeURIComponent(guia)}`),
  agregarVehiculo: (placa, capacidadKg, base) => solicitar('POST', '/api/flota/vehiculos', { placa, capacidadKg, base }),
  eliminarVehiculo: (placa) => solicitar('DELETE', `/api/flota/vehiculos/${encodeURIComponent(placa)}`),
};
