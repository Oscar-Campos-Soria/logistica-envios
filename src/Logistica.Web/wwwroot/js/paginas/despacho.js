// Recepcion y despacho: buffer de recepcion, monticulo animado (arbol + arreglo) y tabla de pedidos.
import { api } from '../api.js';
import { el, tarjeta, tabla, aviso, intentar, insigniaPrioridad, insigniaEstado, formatoKg } from '../ui.js';
import { dibujarBuffer } from '../buffer.js';
import { Reproductor } from '../reproductor.js';

export const titulo = 'Recepción y despacho';

let reproductor = null;
let zonas = null;

export async function mostrar(contenedor) {
  const lienzoMonticulo = el('div');
  const estadoReproductor = el('div', { clase: 'estado-reproductor' });
  reproductor = new Reproductor(lienzoMonticulo, estadoReproductor);
  zonas = { buffer: el('div'), notaBuffer: el('span', { clase: 'nota' }), pedidos: el('div'), resumen: el('span', { clase: 'nota' }) };

  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Recepción y despacho priorizado'),
    el('p', { clase: 'subtitulo' }, 'Los pedidos llegan al buffer FIFO, pasan a la cola de prioridad (montículo binario mínimo) y salen por urgencia: Express primero; a igual prioridad, el más antiguo.'),
    tarjeta('Acciones', null, controles()),
    el('div', { clase: 'rejilla dos' },
      el('section', { clase: 'tarjeta' }, el('h2', {}, 'Buffer de recepción', zonas.notaBuffer), zonas.buffer, leyendaPrioridad()),
      el('section', { clase: 'tarjeta' }, el('h2', {}, 'Pedidos de la sesión', zonas.resumen), zonas.pedidos)),
    el('section', { clase: 'tarjeta' },
      el('h2', {}, 'Cola de prioridad: montículo binario', el('span', { clase: 'nota' }, 'hijo izquierdo = 2i + 1 · hijo derecho = 2i + 2 · padre = ⌊(i − 1) / 2⌋')),
      reproductor.controles, estadoReproductor, lienzoMonticulo, leyendaMonticulo()));

  const estado = await api.despacho();
  pintar(estado);
  reproductor.mostrarEstado(estado.monticulo, `Montículo actual: ${estado.monticulo.length} entradas. Procese o despache para ver la traza animada.`);
}

export function salir() {
  if (reproductor) reproductor.pausar();
}

function controles() {
  const cantidad = el('input', { clase: 'campo', type: 'number', min: 1, max: 100, value: 10 });
  const folio = el('input', { clase: 'campo', type: 'number', min: 1, placeholder: 'folio' });
  return el('div', { clase: 'controles' },
    el('label', {}, 'Generar', cantidad, 'pedidos'),
    el('button', { clase: 'boton', type: 'button', onclick: () => generar(Number(cantidad.value)) }, 'Generar al buffer'),
    el('button', { clase: 'boton primario', type: 'button', onclick: procesar }, 'Procesar recepción'),
    el('button', { clase: 'boton primario', type: 'button', onclick: despachar }, 'Despachar siguiente'),
    el('span', { style: 'width:18px' }),
    folio,
    el('button', { clase: 'boton', type: 'button', onclick: () => cancelar(folio.value) }, 'Cancelar folio'));
}

async function generar(cantidad) {
  const r = await intentar(() => api.generar(cantidad));
  if (!r) return;
  aviso(`${r.generados} pedidos entraron al buffer de recepción.`);
  pintar(r.estado);
  reproductor.mostrarEstado(r.estado.monticulo, 'Los pedidos nuevos esperan en el buffer: procese la recepción para encolarlos en el montículo.');
}

async function procesar() {
  const r = await intentar(() => api.procesar());
  if (!r) return;
  aviso(`${r.procesados} pedidos pasaron del buffer al montículo.`);
  pintar(r.estado);
  if (r.trazas.length > 0) reproductor.cargar(r.trazas);
  else reproductor.mostrarEstado(r.estado.monticulo, 'El buffer estaba vacío: no hubo nada que encolar.');
}

async function despachar() {
  const r = await intentar(() => api.despachar());
  if (!r) return;
  const descartes = r.trazas.length - 1;
  aviso(`Despachado el folio ${r.despachado.folio} (${r.despachado.prioridad})${descartes > 0 ? `; ${descartes} cancelado(s) descartado(s) del frente` : ''}.`);
  pintar(r.estado);
  reproductor.cargar(r.trazas);
}

async function cancelar(folio) {
  if (!folio) return;
  const r = await intentar(() => api.cancelar(folio));
  if (!r) return;
  aviso(`Folio ${r.cancelado.folio} cancelado: sigue en el montículo hasta llegar al frente (eliminación perezosa).`);
  pintar(r.estado);
  reproductor.mostrarEstado(r.estado.monticulo, `Folio ${r.cancelado.folio} cancelado (borde punteado): se descarta cuando llegue a la raíz.`);
}

function pintar(estado) {
  const b = estado.buffer;
  zonas.notaBuffer.textContent = b.capacidad
    ? `estático: cola circular de ${b.capacidad} casillas · ${b.elementos.length} en espera`
    : `dinámico: cola enlazada · ${b.elementos.length} en espera`;
  zonas.buffer.replaceChildren(dibujarBuffer(b));
  zonas.resumen.textContent = `${estado.pedidos.length} pedidos · ${estado.pendientesDeCarga.length} despachados pendientes de carga`;
  const filas = [...estado.pedidos].reverse();
  zonas.pedidos.replaceChildren(tabla([
    { titulo: 'Folio', valor: (p) => p.folio, numero: true },
    { titulo: 'Prioridad', valor: (p) => insigniaPrioridad(p.prioridad) },
    { titulo: 'Estado', valor: (p) => insigniaEstado(p.estado) },
    { titulo: 'Peso', valor: (p) => formatoKg(p.pesoKg), numero: true },
    { titulo: 'Cliente', valor: (p) => p.cliente },
    { titulo: 'Destino', valor: (p) => p.domicilio },
  ], filas, '430px'));
}

function leyendaPrioridad() {
  return el('div', { clase: 'leyenda' },
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#fdeedd;border:2px solid #e8710a' }), 'Express'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#e8eef4;border:2px solid #5f7a95' }), 'Estándar'));
}

function leyendaMonticulo() {
  return el('div', { clase: 'leyenda' },
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#fdeedd;border:2px solid #e8710a' }), 'Express'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#e8eef4;border:2px solid #5f7a95' }), 'Estándar'),
    el('span', {}, el('span', { clase: 'muestra', style: 'border:3px solid #f2b705' }), 'comparando'),
    el('span', {}, el('span', { clase: 'muestra', style: 'border:3px solid #1f5fd6' }), 'intercambiando'),
    el('span', {}, el('span', { clase: 'muestra', style: 'border:3px solid #1e8e3e' }), 'recién encolado'),
    el('span', {}, el('span', { clase: 'muestra', style: 'border:2px dashed #b8c0cc' }), 'cancelado (se descarta al llegar a la raíz)'));
}
