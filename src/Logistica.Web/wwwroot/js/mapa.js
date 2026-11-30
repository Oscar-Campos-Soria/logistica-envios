// Mapa SVG de la red (lo usan "Red y rutas" y "Flota y reparto"). Dibuja lo que devuelve GET /api/red; los estados
// (visitado, arbol de predecesores, ruta, recorridos) solo se marcan con clases CSS y capas: no calcula rutas.
import { svg, texto, colores } from './svg.js';

const RADIO = 17;

function forma(nodo, x, y) {
  if (nodo.tipo === 'AlmacenCentral') {
    return svg('rect', { x: x - RADIO, y: y - RADIO, width: 2 * RADIO, height: 2 * RADIO, rx: 3, clase: 'forma almacen' });
  }
  if (nodo.tipo === 'CentroAcopio') {
    const r = RADIO + 2;
    const puntos = [0, 1, 2, 3, 4, 5].map((k) => {
      const a = (Math.PI / 3) * k;
      return `${(x + r * Math.cos(a)).toFixed(1)},${(y + r * Math.sin(a)).toFixed(1)}`;
    });
    return svg('polygon', { points: puntos.join(' '), clase: 'forma acopio' });
  }
  return svg('circle', { cx: x, cy: y, r: RADIO - 3, clase: 'forma domicilio' });
}

// Segmento recortado para que la linea (y su flecha) termine en el borde del nodo.
function recortar(a, b, inicio, fin) {
  const dx = b.x - a.x;
  const dy = b.y - a.y;
  const largo = Math.hypot(dx, dy) || 1;
  return {
    x1: a.x + (dx * inicio) / largo, y1: a.y + (dy * inicio) / largo,
    x2: b.x - (dx * fin) / largo, y2: b.y - (dy * fin) / largo,
  };
}

const km = (valor) => Number(valor).toLocaleString('es-MX', { maximumFractionDigits: 1 });

// opciones: { alClic(codigo), id } -> objeto con el svg y operaciones para marcar estados.
export function crearMapa(red, opciones = {}) {
  const id = opciones.id || 'mapa';
  const posicion = Object.fromEntries(red.nodos.map((n) => [n.codigo, { x: n.x, y: n.y }]));
  const lienzo = svg('svg', { viewBox: `0 0 ${red.ancho} ${red.alto}`, clase: 'lienzo mapa', role: 'img' },
    svg('defs', {},
      svg('marker', { id: `${id}-flecha`, viewBox: '0 0 10 10', refX: 9, refY: 5, markerWidth: 6, markerHeight: 6, orient: 'auto-start-reverse' },
        svg('path', { d: 'M0,0 L10,5 L0,10 z', fill: '#7a869c' }))));
  const capaAristas = svg('g');
  const capaRecorrido = svg('g', { clase: 'capa-recorrido' });
  const capaNodos = svg('g');
  lienzo.append(capaAristas, capaRecorrido, capaNodos);

  const aristas = new Map();
  for (const a of red.aristas) {
    const p = recortar(posicion[a.origen], posicion[a.destino], RADIO + 2, RADIO + (a.dobleSentido ? 2 : 5));
    const linea = svg('line', { ...p, clase: 'arista', 'marker-end': a.dobleSentido ? null : `url(#${id}-flecha)` });
    const mx = (posicion[a.origen].x + posicion[a.destino].x) / 2;
    const my = (posicion[a.origen].y + posicion[a.destino].y) / 2;
    const etiqueta = svg('g', { clase: 'etiqueta-km' },
      svg('rect', { x: mx - 17, y: my - 9, width: 34, height: 18, rx: 4 }),
      texto(mx, my, km(a.km), { 'font-size': 11.5 }));
    capaAristas.append(linea, etiqueta);
    aristas.set(`${a.origen}|${a.destino}`, linea);
    if (a.dobleSentido) aristas.set(`${a.destino}|${a.origen}`, linea);
  }

  const nodos = new Map();
  const distancias = new Map();
  for (const n of red.nodos) {
    const { x, y } = posicion[n.codigo];
    const distancia = texto(x + 24, y - 22, '', { clase: 'distancia', 'text-anchor': 'start' });
    const grupo = svg('g', { clase: `nodo${n.codigo === red.inaccesible ? ' inaccesible' : ''}`, 'data-codigo': n.codigo, tabindex: 0 },
      forma(n, x, y),
      texto(x, y + 31, n.codigo, { clase: 'codigo-nodo', 'font-size': 12.5 }),
      distancia,
      svg('title', {}, `${n.codigo} · ${n.nombre}`));
    if (opciones.alClic) grupo.addEventListener('click', () => opciones.alClic(n.codigo));
    capaNodos.append(grupo);
    nodos.set(n.codigo, grupo);
    distancias.set(n.codigo, distancia);
  }

  return {
    svg: lienzo,
    posicion,
    arista: (a, b) => aristas.get(`${a}|${b}`),
    nodo: (codigo) => nodos.get(codigo),
    distancia(codigo, valor) {
      distancias.get(codigo).textContent = valor;
    },
    marcarNodo(codigo, clase, activo = true) {
      nodos.get(codigo)?.classList.toggle(clase, activo);
    },
    marcarArista(a, b, clase, activo = true) {
      aristas.get(`${a}|${b}`)?.classList.toggle(clase, activo);
    },
    // Quita marcas dinamicas (excepto las indicadas) y vacia la capa de recorridos.
    limpiar(conservar = []) {
      for (const g of nodos.values()) {
        for (const c of ['visitado', 'actual', 'origen', 'destino', 'inalcanzable', 'en-ruta']) if (!conservar.includes(c)) g.classList.remove(c);
      }
      for (const linea of aristas.values()) linea.classList.remove('arbol', 'ruta', 'mejora', 'no-mejora');
      for (const t of distancias.values()) t.textContent = '';
      capaRecorrido.replaceChildren();
    },
    // Recorrido de un vehiculo: tramos en su color y paradas numeradas.
    recorrido(tramos, paradas, color) {
      capaRecorrido.replaceChildren();
      tramos.forEach((t) => {
        const p = recortar(posicion[t.desde], posicion[t.hacia], RADIO, RADIO);
        capaRecorrido.append(svg('line', { ...p, stroke: color, 'stroke-width': 7, 'stroke-linecap': 'round', opacity: 0.75 }));
      });
      paradas.forEach((codigo, i) => {
        const { x, y } = posicion[codigo];
        capaRecorrido.append(svg('g', { clase: 'parada' },
          svg('circle', { cx: x - 20, cy: y - 20, r: 11, fill: color, stroke: '#fff', 'stroke-width': 2 }),
          texto(x - 20, y - 20, i + 1, { 'font-size': 12, 'font-weight': 700, fill: '#fff' })));
      });
    },
  };
}

export const coloresVehiculo = ['#7b3fbf', '#0b7285', '#c2185b', '#2e7d32'];
export { colores };
