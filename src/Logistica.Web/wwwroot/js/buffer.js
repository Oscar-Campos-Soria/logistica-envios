// Dibujo del buffer de recepcion: anillo de casillas (ColaCircular) o cadena de nodos (ColaEnlazada).
import { lienzo, svg, texto, definirFlecha, colores } from './svg.js';

const relleno = (p) => (p.prioridad === 'Express' ? colores.expressSuave : colores.estandarSuave);
const borde = (p) => (p.prioridad === 'Express' ? colores.express : colores.estandar);

export function dibujarBuffer(buffer) {
  return buffer.capacidad ? anillo(buffer) : cadena(buffer);
}

// Cola circular: casilla k en el angulo k * 360 / capacidad; el elemento i ocupa (frente + i) mod capacidad.
function anillo(buffer) {
  const capacidad = buffer.capacidad;
  const tam = 460;
  const centro = tam / 2;
  const radio = 182;
  const ocupadas = new Map();
  buffer.elementos.forEach((p, i) => ocupadas.set((buffer.indiceFrente + i) % capacidad, p));
  const dibujo = lienzo(tam, tam, definirFlecha('flecha-anillo', colores.primario));
  const punto = (k, r) => {
    const angulo = (-90 + (k * 360) / capacidad) * (Math.PI / 180);
    return { x: centro + r * Math.cos(angulo), y: centro + r * Math.sin(angulo) };
  };
  for (let k = 0; k < capacidad; k++) {
    const p = punto(k, radio);
    const pedido = ocupadas.get(k);
    dibujo.append(svg('g', {},
      svg('circle', { cx: p.x, cy: p.y, r: 11.5, fill: pedido ? relleno(pedido) : '#fff', stroke: pedido ? borde(pedido) : '#c9d2e3', 'stroke-width': pedido ? 2 : 1 }),
      pedido ? texto(p.x, p.y, pedido.folio, { 'font-size': pedido.folio > 99 ? 8 : 9.5, 'font-weight': 700 }) : null));
  }
  const marcar = (k, etiqueta, color, r) => {
    const a = punto(k, r);
    const b = punto(k, radio - 15);
    dibujo.append(svg('line', { x1: a.x, y1: a.y, x2: b.x, y2: b.y, stroke: color, 'stroke-width': 2.5, 'marker-end': 'url(#flecha-anillo)' }));
    dibujo.append(texto(a.x, a.y, etiqueta, { 'font-size': 13, 'font-weight': 700, fill: color }));
  };
  marcar(buffer.indiceFrente, `frente [${buffer.indiceFrente}]`, colores.primario, radio - 62);
  marcar(buffer.indiceFinal, `final [${buffer.indiceFinal}]`, colores.exito, radio - 108);
  dibujo.append(texto(centro, centro - 6, `${buffer.elementos.length} / ${capacidad}`, { 'font-size': 26, 'font-weight': 700 }));
  dibujo.append(texto(centro, centro + 20, 'casillas ocupadas', { 'font-size': 13, fill: '#5b667a' }));
  return dibujo;
}

// Cola enlazada: un nodo por pedido, de frente a final, con flechas "Siguiente".
function cadena(buffer) {
  const porFila = 9;
  const ancho = 88;
  const alto = 40;
  const filas = Math.max(1, Math.ceil(buffer.elementos.length / porFila));
  const dibujo = lienzo(porFila * (ancho + 30) + 40, filas * 80 + 40, definirFlecha('flecha-cadena'));
  if (buffer.elementos.length === 0) {
    dibujo.append(texto(300, 60, 'Cola enlazada vacía (frente = final = null)', { 'font-size': 16, fill: '#8a94a6' }));
    return dibujo;
  }
  buffer.elementos.forEach((p, i) => {
    const x = 20 + (i % porFila) * (ancho + 30);
    const y = 34 + Math.floor(i / porFila) * 80;
    dibujo.append(svg('rect', { x, y, width: ancho, height: alto, rx: 6, fill: relleno(p), stroke: borde(p), 'stroke-width': 2 }));
    dibujo.append(texto(x + ancho / 2, y + alto / 2, `folio ${p.folio}`, { 'font-size': 13, 'font-weight': 700 }));
    if (i === 0) dibujo.append(texto(x + ancho / 2, y - 14, 'frente', { 'font-size': 12, 'font-weight': 700, fill: colores.primario }));
    if (i === buffer.elementos.length - 1) dibujo.append(texto(x + ancho / 2, y + alto + 14, 'final', { 'font-size': 12, 'font-weight': 700, fill: colores.exito }));
    if (i < buffer.elementos.length - 1 && (i + 1) % porFila !== 0) {
      dibujo.append(svg('line', { x1: x + ancho, y1: y + alto / 2, x2: x + ancho + 28, y2: y + alto / 2, stroke: '#5b667a', 'stroke-width': 2, 'marker-end': 'url(#flecha-cadena)' }));
    }
  });
  return dibujo;
}
