// Utilidades SVG. El espacio de nombres se toma de un <svg> interpretado por el propio navegador,
// asi el codigo no contiene ninguna direccion externa.
const NS = (() => {
  const contenedor = document.createElement('div');
  contenedor.innerHTML = '<svg></svg>';
  return contenedor.firstChild.namespaceURI;
})();

export function svg(etiqueta, atributos = {}, ...hijos) {
  const nodo = document.createElementNS(NS, etiqueta);
  for (const [clave, valor] of Object.entries(atributos)) {
    if (valor === undefined || valor === null || valor === false) continue;
    if (clave === 'clase') nodo.setAttribute('class', valor);
    else nodo.setAttribute(clave, valor);
  }
  for (const hijo of hijos.flat()) {
    if (hijo === undefined || hijo === null || hijo === false) continue;
    nodo.append(hijo instanceof Node ? hijo : document.createTextNode(String(hijo)));
  }
  return nodo;
}

export function lienzo(ancho, alto, ...hijos) {
  return svg('svg', { viewBox: `0 0 ${ancho} ${alto}`, clase: 'lienzo', role: 'img' }, ...hijos);
}

export const texto = (x, y, contenido, atributos = {}) =>
  svg('text', { x, y, 'text-anchor': 'middle', 'dominant-baseline': 'central', ...atributos }, contenido);

// Marcador de punta de flecha reutilizable (se agrega una vez por lienzo).
export function definirFlecha(id, color = '#5b667a') {
  return svg('defs', {},
    svg('marker', { id, viewBox: '0 0 10 10', refX: 9, refY: 5, markerWidth: 7, markerHeight: 7, orient: 'auto-start-reverse' },
      svg('path', { d: 'M0,0 L10,5 L0,10 z', fill: color })));
}

export const colores = {
  express: '#e8710a', expressSuave: '#fdeedd', estandar: '#5f7a95', estandarSuave: '#e8eef4',
  primario: '#1f5fd6', comparar: '#f2b705', exito: '#1e8e3e', error: '#c5221f', borde: '#c9d2e3', texto: '#1c2433',
};
