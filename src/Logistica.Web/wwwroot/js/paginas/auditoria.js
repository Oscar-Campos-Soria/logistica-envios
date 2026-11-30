// Auditoria: pilas de deshacer y rehacer (cima arriba) con animacion de la carta que cambia de pila, y bitacora.
import { api } from '../api.js';
import { el, tarjeta, tabla, aviso, intentar, formatoHora } from '../ui.js';

export const titulo = 'Auditoría';

let zonas = null;

export async function mostrar(contenedor) {
  zonas = { deshacer: el('div', { clase: 'pila' }), rehacer: el('div', { clase: 'pila' }), bitacora: el('div'), total: el('span', { clase: 'nota' }) };
  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Auditoría: deshacer y rehacer'),
    el('p', { clase: 'subtitulo' }, 'Cada operación es un comando reversible. Deshacer saca la cima de la pila de deshacer, la revierte y la apila en rehacer; ejecutar una operación nueva vacía la pila de rehacer.'),
    tarjeta('Acciones', null, el('div', { clase: 'controles' },
      el('button', { clase: 'boton primario', type: 'button', onclick: () => mover('deshacer') }, '↶ Deshacer'),
      el('button', { clase: 'boton primario', type: 'button', onclick: () => mover('rehacer') }, '↷ Rehacer'))),
    el('div', { clase: 'pilas' },
      tarjeta('Pila de deshacer', 'cima arriba', zonas.deshacer),
      tarjeta('Pila de rehacer', 'cima arriba', zonas.rehacer)),
    el('section', { clase: 'tarjeta' }, el('h2', {}, 'Bitácora', zonas.total), zonas.bitacora));
  pintar(await api.auditoria());
}

async function mover(accion) {
  const origen = accion === 'deshacer' ? zonas.deshacer : zonas.rehacer;
  const destino = accion === 'deshacer' ? zonas.rehacer : zonas.deshacer;
  const carta = origen.querySelector('.carta.cima');
  const r = await intentar(() => (accion === 'deshacer' ? api.deshacer() : api.rehacer()));
  if (!r) return;
  if (carta) await volar(carta, destino);
  aviso(`${accion === 'deshacer' ? 'Deshecho' : 'Rehecho'}: ${r.descripcion}`);
  pintar(r.estado);
}

// Copia la carta de la cima y la desliza hasta la cima de la otra pila.
function volar(carta, destino) {
  const desde = carta.getBoundingClientRect();
  const hacia = destino.getBoundingClientRect();
  const copia = carta.cloneNode(true);
  copia.classList.add('carta-volando');
  Object.assign(copia.style, { left: `${desde.left}px`, top: `${desde.top}px`, width: `${desde.width}px` });
  document.body.append(copia);
  carta.style.visibility = 'hidden';
  requestAnimationFrame(() => {
    copia.style.transform = `translate(${hacia.left + 12 - desde.left}px, ${hacia.top + 12 - desde.top}px)`;
  });
  return new Promise((resolver) => setTimeout(() => { copia.remove(); resolver(); }, 720));
}

function pila(operaciones) {
  if (operaciones.length === 0) return [el('div', { clase: 'vacia' }, 'Pila vacía')];
  return operaciones.map((descripcion, i) => el('div', { clase: `carta${i === 0 ? ' cima' : ''}` },
    el('div', { clase: 'posicion' }, i === 0 ? 'CIMA' : `posición ${i}`), descripcion));
}

function pintar(estado) {
  zonas.deshacer.replaceChildren(...pila(estado.deshacer));
  zonas.rehacer.replaceChildren(...pila(estado.rehacer));
  zonas.total.textContent = `últimas ${estado.bitacora.length} de ${estado.totalBitacora} entradas (la más reciente primero)`;
  zonas.bitacora.replaceChildren(tabla([
    { titulo: '#', valor: (r) => r.numero, numero: true },
    { titulo: 'Hora', valor: (r) => formatoHora(r.fecha) },
    { titulo: 'Tipo', valor: (r) => r.tipo },
    { titulo: 'Descripción', valor: (r) => r.descripcion },
  ], estado.bitacora, '420px'));
}
