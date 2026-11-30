// Utilidades de interfaz: creacion de elementos, avisos, tarjetas, tablas e insignias.

export function el(etiqueta, atributos = {}, ...hijos) {
  const nodo = document.createElement(etiqueta);
  for (const [clave, valor] of Object.entries(atributos)) {
    if (valor === undefined || valor === null || valor === false) continue;
    if (clave === 'clase') nodo.className = valor;
    else if (clave.startsWith('on')) nodo.addEventListener(clave.slice(2), valor);
    else nodo.setAttribute(clave, valor === true ? '' : valor);
  }
  for (const hijo of hijos.flat()) {
    if (hijo === undefined || hijo === null || hijo === false) continue;
    nodo.append(hijo instanceof Node ? hijo : document.createTextNode(String(hijo)));
  }
  return nodo;
}

export function aviso(mensaje, tipo = 'exito', segundos = 4) {
  const caja = el('div', { clase: `aviso ${tipo}` }, mensaje);
  document.getElementById('avisos').append(caja);
  setTimeout(() => caja.remove(), segundos * 1000);
}

// Aviso rojo con el tipo de excepcion y la estructura que la produjo (ProblemDetails de la API).
export function mostrarError(error) {
  const p = error.problema || { title: error.name, detail: error.message };
  const tipo = p.tipo || p.title || 'Error';
  const donde = p.estructura ? ` en ${p.estructura}` : '';
  const caja = el('div', { clase: 'aviso error' },
    el('span', { clase: 'tipo' }, `${tipo}${donde}${p.status ? ` (HTTP ${p.status})` : ''}`),
    p.detail || error.message);
  document.getElementById('avisos').append(caja);
  setTimeout(() => caja.remove(), 7000);
}

// Ejecuta una accion asincrona mostrando cualquier error como aviso; devuelve undefined si fallo.
export async function intentar(accion) {
  try {
    return await accion();
  } catch (error) {
    mostrarError(error);
    return undefined;
  }
}

export function tarjeta(titulo, nota, ...contenido) {
  return el('section', { clase: 'tarjeta' },
    el('h2', {}, titulo, nota ? el('span', { clase: 'nota' }, nota) : null),
    ...contenido);
}

export function kpi(valor, nombre, acento = false) {
  return el('div', { clase: `tarjeta kpi${acento ? ' acento' : ''}` },
    el('div', { clase: 'valor' }, valor), el('div', { clase: 'nombre' }, nombre));
}

export const insigniaPrioridad = (prioridad) => el('span', { clase: `insignia ${prioridad}` }, prioridad);
export const insigniaEstado = (estado) => el('span', { clase: `insignia estado-${estado}` }, nombreEstado(estado));

export function nombreEstado(estado) {
  return {
    Registrado: 'Registrado', EnColaDespacho: 'En cola', Despachado: 'Despachado',
    AsignadoAVehiculo: 'Asignado', EnRuta: 'En ruta', Entregado: 'Entregado', Cancelado: 'Cancelado',
  }[estado] || estado;
}

// columnas: [{ titulo, valor: fila => texto|Node, numero?: bool }]
export function tabla(columnas, filas, maximoAlto) {
  const cuerpo = el('tbody', {}, filas.map((fila) => el('tr', {},
    columnas.map((c) => el('td', { clase: c.numero ? 'numero' : null }, c.valor(fila))))));
  const contenedor = el('div', { clase: 'tabla-contenedor' },
    el('table', {}, el('thead', {}, el('tr', {}, columnas.map((c) => el('th', { clase: c.numero ? 'numero' : null }, c.titulo)))), cuerpo));
  if (maximoAlto) contenedor.style.maxHeight = maximoAlto;
  return contenedor;
}

export const formatoKg = (kg) => `${Number(kg).toLocaleString('es-MX', { maximumFractionDigits: 1 })} kg`;
export const formatoHora = (iso) => new Date(iso).toLocaleTimeString('es-MX');
