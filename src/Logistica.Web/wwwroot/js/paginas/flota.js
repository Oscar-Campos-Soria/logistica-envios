// Flota y reparto: tarjetas por vehículo, asignación de pendientes, recorrido en el mapa y entregas.
import { api } from '../api.js';
import { el, tarjeta, tabla, aviso, intentar, kpi, insigniaPrioridad, insigniaEstado, formatoKg } from '../ui.js';
import { crearMapa, coloresVehiculo } from '../mapa.js';

export const titulo = 'Flota y reparto';

let z = null;
let mapa = null;
let seleccionado = null;
let colorDe = {};

export async function mostrar(contenedor) {
  const [red, flota] = await Promise.all([api.red(), api.flota()]);
  mapa = crearMapa(red, { id: 'mapa-flota' });
  colorDe = Object.fromEntries(flota.vehiculos.map((v, i) => [v.placa, coloresVehiculo[i % coloresVehiculo.length]]));
  z = { kpis: el('div', { clase: 'rejilla kpis' }), resultado: el('div'), tarjetas: el('div', { clase: 'rejilla vehiculos' }), recorrido: el('div', { clase: 'estado-reproductor' }), tramos: el('div') };
  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Flota, carga y reparto'),
    el('p', { clase: 'subtitulo' }, 'La asignación toma primero los despachados pendientes de carga y luego la cola de prioridad, y elige el vehículo con mejor ajuste. Cada acción queda en la auditoría y se puede deshacer.'),
    z.kpis,
    tarjeta('Asignación', null, el('div', { clase: 'controles' },
      el('button', { clase: 'boton primario', type: 'button', onclick: asignar }, 'Asignar pendientes')), z.resultado),
    z.tarjetas,
    el('section', { clase: 'tarjeta' }, el('h2', {}, 'Recorrido del vehículo', el('span', { clase: 'nota' }, 'vecino más cercano sobre rutas mínimas')),
      z.recorrido, el('div', { clase: 'mapa-compacto' }, mapa.svg), z.tramos));
  pintar(flota);
  const primero = flota.vehiculos.find((v) => v.pedidos.length > 0) || flota.vehiculos[0];
  if (primero) await verRecorrido(primero.placa);
}

function pintar(flota, cambiados = []) {
  z.kpis.replaceChildren(
    kpi(flota.entregados, 'Entregados', true),
    kpi(flota.entregasFallidas, 'Entregas fallidas'),
    kpi(flota.vehiculos.filter((v) => v.estado === 'EnRuta').length, 'Vehículos en ruta'),
    kpi(flota.pendientesDeCarga, 'Despachados pendientes de carga'),
    kpi(flota.enCola, 'En la cola de despacho'));
  z.tarjetas.replaceChildren(...flota.vehiculos.map((v) => tarjetaVehiculo(v, cambiados.includes(v.placa))));
}

function tarjetaVehiculo(v, resaltada) {
  const porcentaje = v.capacidadKg > 0 ? Math.round((100 * v.cargaKg) / v.capacidadKg) : 0;
  const enRuta = v.estado === 'EnRuta';
  const clases = ['tarjeta', 'vehiculo', resaltada ? 'resaltada' : '', seleccionado === v.placa ? 'seleccionada' : ''].join(' ');
  return el('section', { clase: clases, style: `border-top:5px solid ${colorDe[v.placa]}` },
    el('h2', {}, v.placa, el('span', { clase: `insignia ${enRuta ? 'estado-EnRuta' : 'estado-Registrado'}` }, enRuta ? 'EN RUTA' : 'EN BASE'),
      el('span', { clase: 'nota' }, `base ${v.base}`)),
    el('div', { clase: `barra${porcentaje >= 90 ? ' alta' : ''}` }, el('div', { style: `width:${porcentaje}%` })),
    el('div', { clase: 'nota-barra' }, `${porcentaje}% · ${formatoKg(v.cargaKg)} de ${formatoKg(v.capacidadKg)} · ${v.pedidos.length} pedido(s)`),
    v.pedidos.length === 0 ? el('p', { clase: 'vacia' }, 'Sin carga.') : el('ul', { clase: 'pedidos-vehiculo' }, v.pedidos.map((p) => filaPedido(p))),
    el('div', { clase: 'controles' },
      el('button', { clase: 'boton primario', type: 'button', disabled: enRuta || v.pedidos.length === 0, onclick: () => accion(() => api.iniciarRuta(v.placa), v.placa) }, 'Iniciar ruta'),
      el('button', { clase: 'boton', type: 'button', disabled: !enRuta, onclick: () => accion(() => api.finalizarRuta(v.placa), v.placa) }, 'Finalizar ruta'),
      el('button', { clase: 'boton', type: 'button', onclick: () => verRecorrido(v.placa) }, 'Ver recorrido')));
}

function filaPedido(p) {
  const enRuta = p.estado === 'EnRuta';
  return el('li', {},
    el('span', { clase: 'folio' }, `#${p.folio}`), insigniaPrioridad(p.prioridad), el('span', {}, formatoKg(p.pesoKg)),
    el('span', {}, `→ ${p.domicilio}`), insigniaEstado(p.estado),
    enRuta ? el('span', { clase: 'acciones-pedido' },
      el('button', { clase: 'boton mini exito', type: 'button', onclick: () => accion(() => api.entregar(p.folio)) }, 'Entregar'),
      el('button', { clase: 'boton mini', type: 'button', onclick: () => fallida(p.folio) }, 'Entrega fallida')) : null);
}

async function fallida(folio) {
  const motivo = window.prompt(`Motivo de la entrega fallida del pedido ${folio}:`, 'Cliente ausente');
  if (motivo === null) return;
  await accion(() => api.entregaFallida(folio, motivo));
}

async function accion(llamada, placa = seleccionado) {
  const r = await intentar(llamada);
  if (!r) return;
  aviso(r.mensaje);
  pintar(r.estado);
  if (placa) await verRecorrido(placa);
}

async function asignar() {
  const r = await intentar(() => api.asignar());
  if (!r) return;
  const cambiados = [...new Set(r.asignaciones.map((a) => a.placa))];
  aviso(`${r.asignaciones.length} pedido(s) asignados, ${r.rechazados.length} rechazado(s).`);
  z.resultado.replaceChildren(resultadoAsignacion(r));
  pintar(r.estado, cambiados);
  if (cambiados.length > 0) await verRecorrido(seleccionado && cambiados.includes(seleccionado) ? seleccionado : cambiados[0]);
}

function resultadoAsignacion(r) {
  const origen = { ColaDespacho: 'cola de prioridad', PendientesDeCarga: 'pendientes de carga' };
  return el('div', { clase: 'resultado-asignacion' },
    el('p', {}, el('strong', {}, `Detención: ${r.motivo}`), ` — ${r.descripcionMotivo}`),
    r.asignaciones.length === 0 ? el('p', {}, 'No se asignó ningún pedido.') : tabla([
      { titulo: 'Folio', valor: (a) => a.folio, numero: true },
      { titulo: 'Vehículo', valor: (a) => el('strong', { style: `color:${colorDe[a.placa]}` }, a.placa) },
      { titulo: 'Peso', valor: (a) => formatoKg(a.pesoKg), numero: true },
      { titulo: 'Venía de', valor: (a) => origen[a.origen] || a.origen },
    ], r.asignaciones, '260px'),
    r.rechazados.length === 0 ? null : el('div', { clase: 'rechazados' }, el('strong', {}, 'Rechazados (cancelados):'),
      el('ul', {}, r.rechazados.map((x) => el('li', {}, `#${x.folio} (${formatoKg(x.pesoKg)}): ${x.motivo}`)))));
}

async function verRecorrido(placa) {
  const r = await intentar(() => api.recorrido(placa));
  if (!r) return;
  seleccionado = placa;
  document.querySelectorAll('.tarjeta.vehiculo').forEach((t) => t.classList.toggle('seleccionada', t.querySelector('h2').firstChild.textContent === placa));
  mapa.limpiar();
  mapa.marcarNodo(r.base, 'origen');
  r.inalcanzables.forEach((c) => mapa.marcarNodo(c, 'inalcanzable'));
  mapa.recorrido(r.tramos, r.paradas, colorDe[placa]);
  const ruta = [r.base, ...r.paradas, ...(r.regresaABase && r.paradas.length > 0 ? [r.base] : [])].join(' → ');
  z.recorrido.replaceChildren(el('strong', { style: `color:${colorDe[placa]}` }, `${placa} (${r.enRuta ? 'recorrido actual' : 'planificado para su carga'})`),
    r.paradas.length === 0 ? ' · sin paradas.' : ` · ${ruta} · ${r.distanciaTotalKm.toFixed(1)} km`,
    r.inalcanzables.length > 0 ? el('span', { clase: 'texto-error' }, ` · inalcanzables: ${r.inalcanzables.join(', ')}`) : null,
    !r.regresaABase ? el('span', { clase: 'texto-error' }, ' · sin camino de regreso a la base') : null);
  z.tramos.replaceChildren(r.tramos.length === 0 ? '' : tabla([
    { titulo: 'Tramo', valor: (t) => `${t.desde} → ${t.hacia}` },
    { titulo: 'Km', valor: (t) => t.km.toFixed(1), numero: true },
    { titulo: 'Acumulado', valor: (t) => t.acumuladoKm.toFixed(1), numero: true },
  ], r.tramos, '240px'));
}
