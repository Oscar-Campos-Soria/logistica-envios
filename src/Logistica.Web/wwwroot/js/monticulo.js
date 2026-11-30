// Dibujo del monticulo de despacho: arbol binario arriba y su arreglo abajo, con los mismos colores y resaltados.
// Solo dibuja el estado que recibe de la API; no implementa el algoritmo.
import { lienzo, svg, texto, colores } from './svg.js';

const ANCHO = 1120;
const ALTO_NIVEL = 74;
const MARGEN = 34;
const CELDAS_POR_FILA = 26;
const ALTO_FILA = 64;

// Geometria: posicion del nodo i en el arbol y de su casilla en el arreglo.
export function geometria(n) {
  const niveles = n > 0 ? Math.floor(Math.log2(n)) + 1 : 1;
  const radio = Math.max(11, Math.min(21, ANCHO / Math.pow(2, niveles - 1) / 2 - 3));
  const altoArbol = MARGEN + (niveles - 1) * ALTO_NIVEL + radio + 30;
  const ancho = Math.min(42, (ANCHO - 2 * MARGEN) / Math.min(Math.max(n, 1), CELDAS_POR_FILA));
  const nodo = (i) => {
    const nivel = Math.floor(Math.log2(i + 1));
    const posicion = i - (Math.pow(2, nivel) - 1);
    return { x: ((posicion + 0.5) * ANCHO) / Math.pow(2, nivel), y: MARGEN + nivel * ALTO_NIVEL };
  };
  const filas = Math.max(1, Math.ceil(n / CELDAS_POR_FILA));
  const anchoFila = Math.min(n, CELDAS_POR_FILA) * ancho;
  const celda = (i) => ({
    x: (ANCHO - anchoFila) / 2 + (i % CELDAS_POR_FILA) * ancho,
    y: altoArbol + 26 + Math.floor(i / CELDAS_POR_FILA) * ALTO_FILA,
  });
  return { radio, ancho, altoArbol, alto: altoArbol + 26 + filas * ALTO_FILA + 10, nodo, celda };
}

function colorDe(entrada) {
  if (entrada.estado === 'Cancelado') return { relleno: '#f1f3f6', borde: '#b8c0cc', letra: '#8a94a6', guion: '4 3' };
  return entrada.prioridad === 'Express'
    ? { relleno: colores.expressSuave, borde: colores.express, letra: '#8a3f00' }
    : { relleno: colores.estandarSuave, borde: colores.estandar, letra: '#2f4255' };
}

// resaltado: { i, j, tipo: 'Comparar'|'Intercambiar' } o null; nuevo: indice del elemento recien encolado.
export function dibujarMonticulo(estado, resaltado = null, nuevo = -1) {
  const g = geometria(estado.length);
  const dibujo = lienzo(ANCHO, g.alto);
  if (estado.length === 0) {
    dibujo.append(texto(ANCHO / 2, g.alto / 2, 'Montículo vacío', { 'font-size': 18, fill: '#8a94a6' }));
    return dibujo;
  }
  const marcado = (k) => resaltado && (k === resaltado.i || k === resaltado.j);
  const trazo = resaltado && resaltado.tipo === 'Intercambiar' ? colores.primario : colores.comparar;
  for (let i = 1; i < estado.length; i++) {
    const a = g.nodo(Math.floor((i - 1) / 2));
    const b = g.nodo(i);
    dibujo.append(svg('line', { x1: a.x, y1: a.y, x2: b.x, y2: b.y, stroke: '#c9d2e3', 'stroke-width': 1.6 }));
  }
  estado.forEach((entrada, i) => {
    const c = colorDe(entrada);
    const p = g.nodo(i);
    const borde = marcado(i) ? trazo : i === nuevo ? colores.exito : c.borde;
    dibujo.append(svg('g', { clase: 'nodo-heap', 'data-i': i },
      svg('circle', { cx: p.x, cy: p.y, r: g.radio, fill: c.relleno, stroke: borde, 'stroke-width': marcado(i) || i === nuevo ? 4 : 2, 'stroke-dasharray': c.guion }),
      texto(p.x, p.y, entrada.folio, { 'font-size': g.radio > 16 ? 13 : 10, 'font-weight': 700, fill: c.letra })));
  });
  dibujo.append(texto(ANCHO / 2, g.altoArbol + 6, 'Arreglo del montículo (índice → folio)', { 'font-size': 13, fill: '#5b667a' }));
  estado.forEach((entrada, i) => {
    const c = colorDe(entrada);
    const p = g.celda(i);
    const borde = marcado(i) ? trazo : i === nuevo ? colores.exito : '#c9d2e3';
    dibujo.append(svg('g', { clase: 'celda-heap', 'data-i': i },
      texto(p.x + g.ancho / 2, p.y + 8, i, { 'font-size': 10.5, fill: '#5b667a' }),
      svg('rect', { x: p.x + 1, y: p.y + 18, width: g.ancho - 2, height: 30, rx: 4, fill: c.relleno, stroke: borde, 'stroke-width': marcado(i) || i === nuevo ? 3 : 1.2, 'stroke-dasharray': c.guion }),
      texto(p.x + g.ancho / 2, p.y + 33, entrada.folio, { 'font-size': 12, 'font-weight': 700, fill: c.letra })));
  });
  return dibujo;
}

// Anima el intercambio de las posiciones i y j en el arbol y en el arreglo a la vez (transiciones CSS).
export function animarIntercambio(dibujo, n, i, j, duracionMs) {
  const g = geometria(n);
  const mover = (clase, posicion) => {
    const a = dibujo.querySelector(`.${clase}[data-i="${i}"]`);
    const b = dibujo.querySelector(`.${clase}[data-i="${j}"]`);
    if (!a || !b) return;
    const pa = posicion(i);
    const pb = posicion(j);
    for (const [nodo, dx, dy] of [[a, pb.x - pa.x, pb.y - pa.y], [b, pa.x - pb.x, pa.y - pb.y]]) {
      nodo.style.setProperty('--duracion', `${duracionMs}ms`);
      nodo.style.transform = `translate(${dx}px, ${dy}px)`;
    }
  };
  // El arreglo se dibuja con su propia escala de viewBox: las transformaciones usan unidades del viewBox.
  requestAnimationFrame(() => {
    mover('nodo-heap', g.nodo);
    mover('celda-heap', g.celda);
  });
  return new Promise((resolver) => setTimeout(resolver, duracionMs + 40));
}
