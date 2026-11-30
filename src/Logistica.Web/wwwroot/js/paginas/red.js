// Red y rutas: mapa de la red, Dijkstra animado (estados calculados en C#), hoja de ruta y matriz de adyacencia.
import { api } from '../api.js';
import { el, tarjeta, tabla, aviso, intentar } from '../ui.js';
import { crearMapa } from '../mapa.js';
import { Reproductor } from '../reproductor.js';

export const titulo = 'Red y rutas';

const NOMBRES_TIPO = { AlmacenCentral: 'Almacén central', CentroAcopio: 'Centro de acopio', Domicilio: 'Domicilio' };
const km = (valor) => (valor === null || valor === undefined ? '∞' : Number(valor).toLocaleString('es-MX', { maximumFractionDigits: 1 }));

let red = null;
let mapa = null;
let reproductor = null;
let z = null;
let seleccion = { origen: 'ALM-01', destino: 'DOM-07', siguiente: 'origen' };

export async function mostrar(contenedor) {
  red = await api.red();
  reproductor = new Reproductor();
  mapa = crearMapa(red, { id: 'mapa-red', alClic: clicNodo });
  z = {
    origen: selector('origen'), destino: selector('destino'), info: el('div', { clase: 'info-nodo' }, 'Clic en un nodo: el primero es el origen y el segundo el destino.'),
    estado: el('div', { clase: 'estado-reproductor' }), tablaDist: el('div'), cola: el('div'), hoja: el('div'),
  };
  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Red de distribución y rutas mínimas (Dijkstra)'),
    el('p', { clase: 'subtitulo' }, 'Grafo dirigido y ponderado (km). Las calles sin flecha son de doble sentido; las de una flecha, de un solo sentido. DOM-12 solo tiene calle de salida: es inaccesible.'),
    tarjeta('Ruta', null, el('div', { clase: 'controles' },
      el('label', {}, 'Origen', z.origen), el('label', {}, 'Destino', z.destino),
      el('button', { clase: 'boton primario', type: 'button', onclick: calcular }, 'Calcular ruta'),
      el('button', { clase: 'boton', type: 'button', onclick: probarInaccesible }, `Probar ruta a ${red.inaccesible}`)), z.info),
    el('div', { clase: 'rejilla red' },
      el('section', { clase: 'tarjeta' }, el('h2', {}, 'Mapa', el('span', { clase: 'nota' }, 'clic en un nodo para ver su información')),
        reproductor.controles, z.estado, mapa.svg, leyenda()),
      el('section', { clase: 'tarjeta panel-dijkstra' }, el('h2', {}, 'Estado de Dijkstra', el('span', { clase: 'nota' }, 'sincronizado con el paso')),
        z.tablaDist, el('h3', {}, 'Cola de prioridad'), el('p', { clase: 'nota-cola' }, 'Eliminación perezosa: al mejorar una distancia se encola una entrada nueva; la vieja (tachada) queda dentro y se descarta al salir.'), z.cola)),
    el('div', { clase: 'rejilla dos' },
      el('section', { clase: 'tarjeta' }, el('h2', {}, 'Hoja de ruta'), z.hoja),
      el('section', { clase: 'tarjeta' }, el('details', {}, el('summary', {}, 'Matriz de adyacencia (almacenes y centros de acopio, km)'), matriz()))));
  marcarSeleccion();
  reproductor.fijo(() => z.estado.replaceChildren('Elija origen y destino y pulse "Calcular ruta" para animar Dijkstra.'));
}

export function salir() {
  if (reproductor) reproductor.pausar();
}

function selector(papel) {
  return el('select', { clase: 'campo', style: 'width:auto', onchange: (e) => { seleccion[papel] = e.target.value; marcarSeleccion(); } },
    red.nodos.map((n) => el('option', { value: n.codigo, selected: n.codigo === seleccion[papel] }, `${n.codigo} · ${n.nombre}`)));
}

function clicNodo(codigo) {
  const n = red.nodos.find((x) => x.codigo === codigo);
  const salidas = red.aristas.filter((a) => a.origen === codigo || (a.dobleSentido && a.destino === codigo)).length;
  const entradas = red.aristas.filter((a) => a.destino === codigo || (a.dobleSentido && a.origen === codigo)).length;
  seleccion[seleccion.siguiente] = codigo;
  const papel = seleccion.siguiente;
  seleccion.siguiente = papel === 'origen' ? 'destino' : 'origen';
  z.origen.value = seleccion.origen;
  z.destino.value = seleccion.destino;
  z.info.replaceChildren(el('strong', {}, `${n.codigo} · ${n.nombre}`),
    ` — ${NOMBRES_TIPO[n.tipo]}, C.P. ${n.codigo === red.inaccesible ? `${n.codigoPostal} (sin calles de entrada)` : n.codigoPostal}; ${salidas} calle(s) de salida y ${entradas} de entrada. Elegido como ${papel}.`);
  marcarSeleccion();
}

function marcarSeleccion() {
  for (const n of red.nodos) {
    mapa.marcarNodo(n.codigo, 'origen', n.codigo === seleccion.origen);
    mapa.marcarNodo(n.codigo, 'destino', n.codigo === seleccion.destino);
  }
}

async function calcular() {
  const r = await intentar(() => api.calcularRuta(seleccion.origen, seleccion.destino));
  if (!r) return;
  aviso(`Ruta ${r.origen} → ${r.destino}: ${km(r.distanciaKm)} km en ${r.pasos.length} pasos de Dijkstra.`);
  z.hoja.replaceChildren(hoja(r));
  reproductor.cargar(r.estados.length, (k) => dibujar(r, k), (k) => transicion(r, k));
}

async function probarInaccesible() {
  seleccion = { ...seleccion, destino: red.inaccesible };
  z.destino.value = red.inaccesible;
  marcarSeleccion();
  await calcular(); // la API responde 409 CaminoInexistenteException: se muestra como aviso rojo
}

// Cuadro k: estado k de la traza (0 = inicial). Solo pinta los datos que llegaron de C#.
function dibujar(r, k) {
  const e = r.estados[k];
  const ultimo = k === r.estados.length - 1;
  mapa.limpiar(['origen', 'destino']);
  r.vertices.forEach((v, i) => {
    mapa.distancia(v, km(e.distancias[i]));
    mapa.marcarNodo(v, 'visitado', e.visitados[i]);
    if (e.predecesores[i]) mapa.marcarArista(e.predecesores[i], v, 'arbol');
  });
  const paso = k > 0 ? r.pasos[k - 1] : null;
  if (paso) mapa.marcarNodo(paso.extraido, 'actual');
  if (ultimo) r.camino.forEach((v, i) => i > 0 && mapa.marcarArista(r.camino[i - 1], v, 'ruta'));
  z.estado.replaceChildren(...descripcion(r, k, paso, ultimo));
  z.tablaDist.replaceChildren(tablaDistancias(r, e, paso));
  z.cola.replaceChildren(listaCola(e));
}

function descripcion(r, k, paso, ultimo) {
  if (ultimo) {
    return [el('strong', { clase: 'total-ruta' }, `Ruta mínima ${r.camino.join(' → ')}: ${km(r.distanciaKm)} km`),
      ` · ${r.pasos.length} pasos, ${r.entradasDescartadas} entradas obsoletas descartadas.`];
  }
  if (!paso) return [el('strong', {}, 'Estado inicial'), `: dist(${r.origen}) = 0 y el resto ∞; la cola solo tiene a ${r.origen}.`];
  const relajaciones = paso.relajaciones.map((x) => `${x.vecino} ${km(x.anterior)}→${km(x.nueva)} ${x.mejoro ? '(mejora)' : '(no)'}`).join(', ');
  return [el('strong', {}, `Paso ${k} de ${r.pasos.length}: se extrae ${paso.extraido} con ${km(paso.distancia)} km (definitiva)`),
    ` · relajaciones: ${relajaciones || 'ninguna'}`];
}

// Anima el paso k -> k+1: rellena el extraido y hace parpadear cada arista relajada (verde mejora, gris no).
async function transicion(r, k) {
  const paso = r.pasos[k];
  mapa.marcarNodo(paso.extraido, 'actual');
  mapa.marcarNodo(paso.extraido, 'visitado');
  const duracion = Math.max(220, reproductor.duracion / Math.max(1, paso.relajaciones.length));
  for (const x of paso.relajaciones) {
    const clase = x.mejoro ? 'mejora' : 'no-mejora';
    mapa.marcarArista(paso.extraido, x.vecino, clase);
    if (x.mejoro) mapa.distancia(x.vecino, km(x.nueva));
    await new Promise((resolver) => setTimeout(resolver, duracion));
    mapa.marcarArista(paso.extraido, x.vecino, clase, false);
  }
}

function tablaDistancias(r, e, paso) {
  const filas = r.vertices.map((v, i) => ({ v, d: e.distancias[i], p: e.predecesores[i], visitado: e.visitados[i] }));
  const contenedor = tabla([
    { titulo: 'Vértice', valor: (f) => f.v },
    { titulo: 'Distancia', valor: (f) => km(f.d), numero: true },
    { titulo: 'Predecesor', valor: (f) => f.p || '—' },
    { titulo: 'Visitado', valor: (f) => (f.visitado ? '✔' : '') },
  ], filas, '360px');
  contenedor.querySelectorAll('tbody tr').forEach((tr, i) => {
    if (paso && filas[i].v === paso.extraido) tr.classList.add('fila-actual');
    else if (filas[i].visitado) tr.classList.add('fila-visitada');
  });
  return contenedor;
}

function listaCola(e) {
  if (e.cola.length === 0) return el('div', { clase: 'cola-vacia' }, 'Cola vacía: el algoritmo terminó.');
  return el('ol', { clase: 'cola-dijkstra' }, e.cola.map((c) =>
    el('li', { clase: c.obsoleta ? 'obsoleta' : null, title: c.obsoleta ? 'Entrada obsoleta: se descartará al desencolarla' : null }, `${c.vertice} · ${km(c.distancia)} km`)));
}

function hoja(r) {
  if (r.hojaDeRuta.length === 0) return el('p', {}, 'El origen es el destino: no hay tramos.');
  return tabla([
    { titulo: '#', valor: (t) => t.n, numero: true },
    { titulo: 'Tramo', valor: (t) => `${t.desde} → ${t.hacia}` },
    { titulo: 'Km', valor: (t) => km(t.km), numero: true },
    { titulo: 'Acumulado', valor: (t) => km(t.acumuladoKm), numero: true },
  ], r.hojaDeRuta.map((t, i) => ({ ...t, n: i + 1 })));
}

function matriz() {
  const m = red.matriz;
  return tabla([{ titulo: '', valor: (f) => el('strong', {}, f.codigo) },
    ...m.codigos.map((c, j) => ({ titulo: c, valor: (f) => (f.km[j] === null ? '—' : km(f.km[j])), numero: true }))],
  m.codigos.map((codigo, i) => ({ codigo, km: m.km[i] })));
}

function leyenda() {
  return el('div', { clase: 'leyenda' },
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#1f5fd6' }), 'Almacén'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#1e8e3e' }), 'Centro de acopio'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#aab4c3;border-radius:50%' }), 'Domicilio'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#1f5fd6;height:4px' }), 'árbol de predecesores'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#1e8e3e;height:4px' }), 'relajación que mejora'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#9aa6bb;height:4px' }), 'relajación sin mejora'),
    el('span', {}, el('span', { clase: 'muestra', style: 'background:#c5221f;height:5px' }), 'ruta mínima'));
}
