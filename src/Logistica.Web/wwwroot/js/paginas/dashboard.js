// Dashboard: indicadores, ocupacion de la flota y flujo de estados del pedido con su conteo.
import { api } from '../api.js';
import { el, kpi, tarjeta, formatoKg, nombreEstado } from '../ui.js';
import { lienzo, svg, texto, definirFlecha, colores } from '../svg.js';

export const titulo = 'Dashboard';

export async function mostrar(contenedor) {
  const d = await api.dashboard();
  const total = d.pedidosPorEstado.reduce((suma, e) => suma + e.cantidad, 0);
  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Estado general de la operación'),
    el('div', { clase: 'rejilla kpis' },
      kpi(total, 'Pedidos en la sesión', true),
      kpi(d.enBuffer, 'En el buffer de recepción'),
      kpi(d.enCola, 'En la cola de prioridad (montículo)'),
      kpi(d.pendientesDeCarga, 'Despachados pendientes de carga'),
      kpi(d.entregados, 'Entregados'),
      kpi(d.entregasFallidas, 'Entregas fallidas'),
      kpi(`${d.vehiculosEnRuta} / ${d.flota.length}`, 'Vehículos en ruta'),
      kpi(`${d.operacionesDeshacer} / ${d.operacionesRehacer}`, 'Pila deshacer / rehacer')),
    tarjeta('Flujo de estados del pedido', 'conteo actual por estado', flujo(d.pedidosPorEstado)),
    tarjeta('Ocupación de la flota', 'capacidad de carga usada por vehículo', ...d.flota.map(vehiculo)));
}

function vehiculo(v) {
  const porcentaje = v.capacidadKg > 0 ? Math.round((100 * v.cargaKg) / v.capacidadKg) : 0;
  const barra = el('div', { clase: `barra${porcentaje >= 90 ? ' alta' : ''}` }, el('div', { style: `width:${porcentaje}%` }));
  return el('div', { clase: 'fila-vehiculo' },
    el('strong', {}, v.placa),
    barra,
    el('span', {}, `${porcentaje}% · ${formatoKg(v.cargaKg)} / ${formatoKg(v.capacidadKg)} · ${v.pedidos} ped.${v.estado === 'EnRuta' ? ' · EN RUTA' : ''}`));
}

// Posiciones fijas del diagrama (solo presentacion): camino principal arriba, cancelado abajo.
const posiciones = {
  Registrado: [80, 60], EnColaDespacho: [240, 60], Despachado: [400, 60], AsignadoAVehiculo: [560, 60],
  EnRuta: [720, 60], Entregado: [880, 60], Cancelado: [240, 175],
};
const flechas = [
  ['Registrado', 'EnColaDespacho'], ['EnColaDespacho', 'Despachado'], ['Despachado', 'AsignadoAVehiculo'],
  ['AsignadoAVehiculo', 'EnRuta'], ['EnRuta', 'Entregado'], ['Registrado', 'Cancelado'], ['EnColaDespacho', 'Cancelado'],
];

function flujo(conteos) {
  const cantidad = Object.fromEntries(conteos.map((c) => [c.estado, c.cantidad]));
  const dibujo = lienzo(960, 220, definirFlecha('flecha-flujo'));
  for (const [desde, hacia] of flechas) {
    const [x1, y1] = posiciones[desde];
    const [x2, y2] = posiciones[hacia];
    const vertical = y1 !== y2;
    dibujo.append(svg('line', {
      x1: vertical ? x1 + 30 : x1 + 66, y1: vertical ? y1 + 32 : y1, x2: vertical ? x2 : x2 - 66, y2: vertical ? y2 - 30 : y2,
      stroke: '#9aa6bb', 'stroke-width': 2, 'marker-end': 'url(#flecha-flujo)',
    }));
  }
  for (const [estado, [x, y]] of Object.entries(posiciones)) {
    const n = cantidad[estado] || 0;
    const activo = n > 0;
    dibujo.append(svg('g', {},
      svg('rect', { x: x - 66, y: y - 30, width: 132, height: 60, rx: 10, fill: activo ? '#e6eefc' : '#f4f6fa', stroke: activo ? colores.primario : colores.borde, 'stroke-width': activo ? 2 : 1 }),
      texto(x, y - 10, nombreEstado(estado), { 'font-size': 13, fill: '#5b667a' }),
      texto(x, y + 12, n, { 'font-size': 20, 'font-weight': 700, fill: activo ? colores.primario : '#9aa6bb' })));
  }
  return dibujo;
}
