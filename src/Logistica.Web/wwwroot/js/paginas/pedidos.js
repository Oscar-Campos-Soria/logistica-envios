// Pedidos: busqueda de guia (tabla hash contra secuencial), consulta con filtros, detalle con historial, alta manual y
// cancelacion. Las reglas (pesos, prioridades, cliente, buffer lleno, cancelacion) las aplica la API.
import { api } from '../api.js';
import { el, tabla, aviso, intentar, modal, confirmar, panelLateral, grupoCampo, limpiarErrores, errorEnCampo, errorDeApi,
  insigniaPrioridad, insigniaEstado, nombreEstado, formatoKg, formatoHora } from '../ui.js';

export const titulo = 'Pedidos';

const ESTADOS = ['Registrado', 'EnColaDespacho', 'Despachado', 'AsignadoAVehiculo', 'EnRuta', 'Entregado', 'Cancelado'];
const TERMINALES = ['Entregado', 'Cancelado'];
const PESO_MIN = 0.1;
const PESO_MAX = 1000;

let z = null;
const filtros = { estado: '', prioridad: '', texto: '' };

export async function mostrar(contenedor) {
  z = { guia: el('div', { clase: 'resultado-guia' }), tabla: el('div'), resumen: el('span', { clase: 'nota' }) };
  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Pedidos'),
    el('section', { clase: 'tarjeta' }, el('h2', {}, 'Buscar guía', el('span', { clase: 'nota' }, 'tabla hash O(1) contra búsqueda secuencial O(n)')),
      buscadorGuia(), z.guia),
    el('section', { clase: 'tarjeta' },
      el('h2', {}, 'Pedidos de la sesión', z.resumen,
        el('button', { clase: 'boton primario derecha', type: 'button', onclick: nuevoPedido }, '+ Nuevo pedido')),
      barraFiltros(), z.tabla));
  await recargar();
}

export function salir() {
  document.querySelectorAll('.panel-lateral').forEach((p) => p.remove());
}

// ---------- Busqueda de guia ----------

function buscadorGuia() {
  const entrada = el('input', { clase: 'campo ancho', type: 'text', placeholder: 'GUIA-000001' });
  const buscar = async () => {
    if (!entrada.value.trim()) return;
    const r = await intentar(() => api.guia(entrada.value.trim()));
    if (r) z.guia.replaceChildren(resultadoGuia(r));
  };
  entrada.addEventListener('keydown', (e) => { if (e.key === 'Enter') buscar(); });
  return el('div', { clase: 'controles' }, entrada, el('button', { clase: 'boton primario', type: 'button', onclick: buscar }, 'Buscar'));
}

function resultadoGuia(r) {
  const us = (v) => `${Number(v).toLocaleString('es-MX', { maximumFractionDigits: 1 })} µs`;
  if (!r.encontrada) {
    return el('p', { clase: 'texto-error' }, `La guía ${r.guia} no existe (la tabla hash lo supo en ${us(r.microsegundosHash)}).`);
  }
  const maximo = Math.max(r.microsegundosHash, r.microsegundosSecuencial, 0.001);
  const barra = (nombre, valor, clase) => el('div', { clase: 'fila-comparacion' },
    el('span', {}, nombre), el('div', { clase: 'barra' }, el('div', { clase, style: `width:${Math.max(1, (100 * valor) / maximo)}%` })), el('strong', {}, us(valor)));
  return el('div', {},
    el('p', {}, el('strong', {}, r.paquete.guia), ` · ${formatoKg(r.paquete.pesoKg)} · `, insigniaPrioridad(r.paquete.prioridad),
      r.pedido ? el('span', {}, ` · pedido #${r.pedido.folio} de ${r.pedido.cliente} · `, insigniaEstado(r.pedido.estado)) : null,
      r.pedido ? el('button', { clase: 'boton mini', type: 'button', onclick: () => detalle(r.pedido.folio) }, 'Ver pedido') : null),
    barra('Tabla hash', r.microsegundosHash, 'rapida'),
    barra(`Secuencial (${r.paquetesEnCatalogo} paquetes)`, r.microsegundosSecuencial, 'lenta'),
    el('p', { clase: 'nota' }, 'Una sola medición, después de una llamada de calentamiento; las mediciones rigurosas están en el banco de pruebas.'));
}

// ---------- Filtros y tabla ----------

function barraFiltros() {
  const estado = el('select', { clase: 'campo', onchange: (e) => { filtros.estado = e.target.value; recargar(); } },
    el('option', { value: '' }, 'Todos los estados'), ESTADOS.map((s) => el('option', { value: s }, nombreEstado(s))));
  const prioridad = el('select', { clase: 'campo', onchange: (e) => { filtros.prioridad = e.target.value; recargar(); } },
    el('option', { value: '' }, 'Todas las prioridades'), el('option', { value: 'Express' }, 'Express'), el('option', { value: 'Estandar' }, 'Estándar'));
  let espera = null;
  const texto = el('input', { clase: 'campo ancho', type: 'search', placeholder: 'Folio, cliente o guía', oninput: (e) => {
    filtros.texto = e.target.value;
    clearTimeout(espera);
    espera = setTimeout(recargar, 300);
  } });
  return el('div', { clase: 'controles filtros' }, el('label', {}, 'Estado', estado), el('label', {}, 'Prioridad', prioridad), texto);
}

async function recargar() {
  const pedidos = await intentar(() => api.pedidos(filtros));
  if (!pedidos) return;
  z.resumen.textContent = `${pedidos.length} pedido(s)`;
  z.tabla.replaceChildren(tabla([
    { titulo: 'Folio', valor: (p) => p.folio, numero: true },
    { titulo: 'Prioridad', valor: (p) => insigniaPrioridad(p.prioridad) },
    { titulo: 'Estado', valor: (p) => insigniaEstado(p.estado) },
    { titulo: 'Peso', valor: (p) => formatoKg(p.pesoKg), numero: true },
    { titulo: 'Paq.', valor: (p) => p.paquetes, numero: true },
    { titulo: 'Cliente', valor: (p) => p.cliente },
    { titulo: 'Destino', valor: (p) => p.domicilio },
    { titulo: 'Acciones', valor: (p) => el('span', { clase: 'acciones-fila' },
      el('button', { clase: 'boton mini', type: 'button', onclick: () => detalle(p.folio) }, 'Ver'),
      el('button', { clase: 'boton mini peligro', type: 'button', disabled: TERMINALES.includes(p.estado),
        title: TERMINALES.includes(p.estado) ? 'El pedido ya terminó' : null, onclick: () => cancelar(p) }, 'Cancelar')) },
  ], pedidos, '520px'));
}

async function cancelar(p) {
  const ok = await confirmar('Cancelar pedido', `¿Cancelar el pedido #${p.folio} de ${p.cliente}? Se puede deshacer desde Auditoría.`, 'Cancelar pedido');
  if (!ok) return;
  const r = await intentar(() => api.cancelarPedido(p.folio));
  if (!r) return;
  aviso(`Pedido #${p.folio} cancelado.`);
  await recargar();
}

// ---------- Detalle ----------

async function detalle(folio) {
  const d = await intentar(() => api.pedido(folio));
  if (!d) return;
  const p = d.pedido;
  panelLateral(`Pedido #${p.folio}`, el('div', {},
    el('p', {}, insigniaPrioridad(p.prioridad), ' ', insigniaEstado(p.estado)),
    el('dl', { clase: 'datos' },
      el('dt', {}, 'Cliente'), el('dd', {}, `${p.cliente} (id ${d.clienteId})`),
      el('dt', {}, 'Destino'), el('dd', {}, `${d.destino} · ${d.nombreDestino}`),
      el('dt', {}, 'Peso total'), el('dd', {}, `${formatoKg(p.pesoKg)} en ${p.paquetes} paquete(s)`)),
    el('h3', {}, 'Paquetes y guías'),
    tabla([
      { titulo: 'Guía', valor: (q) => q.guia },
      { titulo: 'Peso', valor: (q) => formatoKg(q.pesoKg), numero: true },
      { titulo: 'Prioridad', valor: (q) => insigniaPrioridad(q.prioridad) },
    ], d.paquetes),
    el('h3', {}, 'Historial'),
    lineaDeTiempo(d)));
}

function lineaDeTiempo(d) {
  const p = d.pedido;
  const eventos = [{ hora: p.fechaRegistro, texto: 'Registrado en el buffer de recepción', tipo: 'Alta' },
    ...d.historial.map((h) => ({ hora: h.fecha, texto: h.descripcion, tipo: h.tipo }))];
  return el('ol', { clase: 'linea-tiempo' },
    eventos.map((e) => el('li', {}, el('span', { clase: 'hora' }, formatoHora(e.hora)), el('strong', {}, e.tipo), ` ${e.texto}`)),
    el('li', { clase: 'actual' }, el('strong', {}, 'Estado actual: '), insigniaEstado(p.estado)));
}

// ---------- Alta manual ----------

async function nuevoPedido() {
  const clientes = await intentar(() => api.clientes());
  if (!clientes) return;
  const selector = el('select', { clase: 'campo ancho' }, el('option', { value: '' }, '— elija un cliente —'),
    clientes.map((c) => el('option', { value: c.id }, `${c.id} · ${c.nombre} — ${c.domicilio} ${c.nombreDomicilio}${c.accesible ? '' : ' (sin acceso)'}`)));
  const filas = el('div', { clase: 'filas-paquetes' });
  const total = el('strong', {});
  const form = el('form', { clase: 'formulario', onsubmit: (e) => e.preventDefault() },
    grupoCampo('Cliente', selector, 'cliente'),
    el('div', { clase: 'grupo-campo', 'data-campo': 'paquetes' }, el('span', { clase: 'etiqueta' }, 'Paquetes'), filas, el('span', { clase: 'error-campo' })),
    el('div', { clase: 'controles' }, el('button', { clase: 'boton', type: 'button', onclick: () => agregarFila(filas, total) }, '+ Agregar paquete'),
      el('span', { clase: 'derecha' }, 'Total: ', total)));
  agregarFila(filas, total);
  modal('Nuevo pedido', form, [
    { texto: 'Cancelar' },
    { texto: 'Registrar pedido', clase: 'primario', accion: (cerrar) => guardarPedido(form, selector.value, filas, cerrar) },
  ]);
}

function agregarFila(filas, total) {
  const peso = el('input', { clase: 'campo', type: 'number', min: PESO_MIN, max: PESO_MAX, step: 0.1, value: 1, oninput: () => actualizarTotal(filas, total) });
  const prioridad = el('select', { clase: 'campo' }, el('option', { value: 'Estandar' }, 'Estándar'), el('option', { value: 'Express' }, 'Express'));
  const fila = el('div', { clase: 'fila-paquete' }, el('span', { clase: 'numero-fila' }), peso, el('span', {}, 'kg'), prioridad,
    el('button', { clase: 'boton mini', type: 'button', onclick: () => { fila.remove(); actualizarTotal(filas, total); } }, 'Quitar'),
    el('span', { clase: 'error-campo' }));
  filas.append(fila);
  actualizarTotal(filas, total);
}

function actualizarTotal(filas, total) {
  const lista = [...filas.querySelectorAll('.fila-paquete')];
  lista.forEach((f, i) => {
    f.querySelector('.numero-fila').textContent = `${i + 1}.`;
    f.querySelector('button').disabled = lista.length === 1; // minimo un paquete
  });
  const suma = lista.reduce((s, f) => s + (Number(f.querySelector('input').value) || 0), 0);
  total.textContent = formatoKg(suma);
}

async function guardarPedido(form, clienteId, filas, cerrar) {
  limpiarErrores(form);
  filas.querySelectorAll('.fila-paquete .error-campo').forEach((e) => { e.textContent = ''; });
  if (!clienteId) errorEnCampo(form, 'cliente', 'Elija el cliente.');
  const paquetes = [...filas.querySelectorAll('.fila-paquete')].map((f) => {
    const peso = Number(f.querySelector('input').value);
    if (!(peso >= PESO_MIN && peso <= PESO_MAX)) f.querySelector('.error-campo').textContent = `El peso debe estar entre ${PESO_MIN} y ${PESO_MAX} kg.`;
    return { pesoKg: peso, prioridad: f.querySelector('select').value };
  });
  if (form.querySelector('.con-error') || [...filas.querySelectorAll('.error-campo')].some((e) => e.textContent)) return;
  try {
    const r = await api.crearPedido(Number(clienteId), paquetes);
    cerrar();
    aviso(`Pedido #${r.pedido.folio} registrado en el buffer. Guías: ${r.guias.join(', ')}.`, 'exito', 8);
    await recargar();
  } catch (error) {
    const campo = error.problema && error.problema.campo;
    errorDeApi(form, campo === 'pesoKg' || campo === 'prioridad' ? { ...error, problema: { ...error.problema, campo: 'paquetes' } } : error);
  }
}
