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

// ---------- Ventanas modales, confirmaciones, panel lateral y errores por campo (W3) ----------

// Abre una ventana modal; devuelve { elemento, cerrar }. botones: [{ texto, clase, accion }] (accion puede ser async).
export function modal(titulo, cuerpo, botones = []) {
  const fondo = el('div', { clase: 'modal-fondo', role: 'dialog', 'aria-modal': 'true' });
  const cerrar = () => fondo.remove();
  const pie = el('div', { clase: 'modal-pie' }, botones.map((b) => el('button', {
    clase: `boton ${b.clase || ''}`, type: 'button', onclick: () => b.accion ? b.accion(cerrar) : cerrar(),
  }, b.texto)));
  const caja = el('div', { clase: 'modal' },
    el('div', { clase: 'modal-cabecera' }, el('h2', {}, titulo),
      el('button', { clase: 'boton mini', type: 'button', 'aria-label': 'Cerrar', onclick: cerrar }, '✕')),
    el('div', { clase: 'modal-cuerpo' }, cuerpo), pie);
  fondo.append(caja);
  fondo.addEventListener('click', (e) => { if (e.target === fondo) cerrar(); });
  document.addEventListener('keydown', function escape(e) {
    if (e.key === 'Escape') { cerrar(); document.removeEventListener('keydown', escape); }
  });
  document.body.append(fondo);
  const primero = caja.querySelector('input, select');
  if (primero) primero.focus();
  return { elemento: caja, cerrar };
}

// Confirmacion con dos botones; resuelve true si se acepta.
export function confirmar(titulo, mensaje, textoAceptar = 'Aceptar', peligro = true) {
  return new Promise((resolver) => {
    modal(titulo, el('p', {}, mensaje), [
      { texto: 'Cancelar', accion: (cerrar) => { cerrar(); resolver(false); } },
      { texto: textoAceptar, clase: peligro ? 'peligro' : 'primario', accion: (cerrar) => { cerrar(); resolver(true); } },
    ]);
  });
}

// Panel deslizable a la derecha (detalle); devuelve { cerrar }.
export function panelLateral(titulo, contenido) {
  document.querySelectorAll('.panel-lateral').forEach((p) => p.remove());
  const panel = el('aside', { clase: 'panel-lateral', role: 'complementary' },
    el('div', { clase: 'modal-cabecera' }, el('h2', {}, titulo),
      el('button', { clase: 'boton mini', type: 'button', 'aria-label': 'Cerrar', onclick: () => panel.remove() }, '✕')),
    el('div', { clase: 'panel-contenido' }, contenido));
  document.body.append(panel);
  return { cerrar: () => panel.remove() };
}

// Grupo de formulario: etiqueta, control y un espacio para el mensaje de error del campo `campo`.
export function grupoCampo(etiqueta, control, campo) {
  return el('label', { clase: 'grupo-campo', 'data-campo': campo }, el('span', { clase: 'etiqueta' }, etiqueta), control, el('span', { clase: 'error-campo' }));
}

export function limpiarErrores(formulario) {
  formulario.querySelectorAll('.error-campo').forEach((e) => { e.textContent = ''; });
  formulario.querySelectorAll('.con-error').forEach((e) => e.classList.remove('con-error'));
}

// Muestra un mensaje bajo el campo indicado; devuelve false si el formulario no tiene ese campo.
export function errorEnCampo(formulario, campo, mensaje) {
  const grupo = campo && formulario.querySelector(`[data-campo="${campo}"]`);
  if (!grupo) return false;
  grupo.classList.add('con-error');
  grupo.querySelector('.error-campo').textContent = mensaje;
  return true;
}

// Error de la API en un formulario: bajo el campo si la API lo indica (ProblemDetails.campo); si no, aviso rojo.
export function errorDeApi(formulario, error) {
  const p = error.problema || {};
  if (!errorEnCampo(formulario, p.campo, p.detail || error.message)) mostrarError(error);
}
