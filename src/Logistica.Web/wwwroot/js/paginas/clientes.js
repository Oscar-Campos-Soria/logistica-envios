// Clientes: alta, consulta, cambio y baja. El domicilio se elige de los nodos DOM-xx de la red; las reglas (nombre,
// domicilio valido, baja sin pedidos activos) las aplica la API.
import { api } from '../api.js';
import { el, tarjeta, tabla, aviso, intentar, modal, confirmar, grupoCampo, limpiarErrores, errorEnCampo, errorDeApi } from '../ui.js';

export const titulo = 'Clientes';

let z = null;
let domicilios = [];
let inaccesible = '';

export async function mostrar(contenedor) {
  const [red, clientes] = await Promise.all([api.red(), api.clientes()]);
  domicilios = red.nodos.filter((n) => n.tipo === 'Domicilio');
  inaccesible = red.inaccesible;
  z = { tabla: el('div'), resumen: el('span', { clase: 'nota' }) };
  contenedor.append(
    el('h2', { clase: 'titulo-pagina' }, 'Clientes'),
    el('p', { clase: 'subtitulo' }, 'Directorio de clientes (tabla hash por id). Un cliente con pedidos activos no se puede eliminar; un cambio de domicilio no afecta a los pedidos ya registrados.'),
    el('section', { clase: 'tarjeta' },
      el('h2', {}, 'Directorio', z.resumen,
        el('button', { clase: 'boton primario derecha', type: 'button', onclick: () => formulario(null) }, '+ Agregar cliente')),
      z.tabla));
  pintar(clientes);
}

function pintar(clientes) {
  z.resumen.textContent = `${clientes.length} clientes`;
  z.tabla.replaceChildren(tabla([
    { titulo: 'Id', valor: (c) => c.id, numero: true },
    { titulo: 'Nombre', valor: (c) => c.nombre },
    { titulo: 'Domicilio', valor: (c) => el('span', {}, `${c.domicilio} · ${c.nombreDomicilio}`, c.accesible ? null : el('span', { clase: 'advertencia' }, ' ⚠ sin acceso por la red')) },
    { titulo: 'C.P.', valor: (c) => c.codigoPostal },
    { titulo: 'Pedidos activos', valor: (c) => c.pedidosActivos, numero: true },
    { titulo: 'Acciones', valor: (c) => el('span', { clase: 'acciones-fila' },
      el('button', { clase: 'boton mini', type: 'button', onclick: () => formulario(c) }, 'Editar'),
      el('button', { clase: 'boton mini peligro', type: 'button', onclick: () => eliminar(c) }, 'Eliminar')) },
  ], clientes, '560px'));
}

async function recargar() {
  const clientes = await intentar(() => api.clientes());
  if (clientes) pintar(clientes);
}

function selectorDomicilio(actual) {
  const nota = el('span', { clase: 'advertencia' });
  const selector = el('select', { clase: 'campo ancho', onchange: () => avisoAcceso(selector, nota) },
    el('option', { value: '' }, '— elija un domicilio —'),
    domicilios.map((n) => el('option', { value: n.codigo, selected: n.codigo === actual },
      `${n.codigo} · ${n.nombre}${n.codigo === inaccesible ? ' (sin acceso por la red)' : ''}`)));
  avisoAcceso(selector, nota);
  return { selector, nota };
}

function avisoAcceso(selector, nota) {
  nota.textContent = selector.value === inaccesible ? '⚠ Este domicilio no tiene calles de entrada: sus pedidos no se podrán entregar.' : '';
}

function formulario(cliente) {
  const nombre = el('input', { clase: 'campo ancho', type: 'text', maxlength: 100, value: cliente ? cliente.nombre : '' });
  const { selector, nota } = selectorDomicilio(cliente ? cliente.domicilio : '');
  const form = el('form', { clase: 'formulario', onsubmit: (e) => e.preventDefault() },
    grupoCampo('Nombre', nombre, 'nombre'), grupoCampo('Domicilio', selector, 'domicilio'), nota);
  modal(cliente ? `Editar cliente ${cliente.id}` : 'Agregar cliente', form, [
    { texto: 'Cancelar' },
    { texto: 'Guardar', clase: 'primario', accion: (cerrar) => guardar(form, cliente, nombre.value, selector.value, cerrar) },
  ]);
}

async function guardar(form, cliente, nombre, domicilio, cerrar) {
  limpiarErrores(form);
  if (!nombre.trim()) errorEnCampo(form, 'nombre', 'Escriba el nombre del cliente.');
  if (!domicilio) errorEnCampo(form, 'domicilio', 'Elija un domicilio de la red.');
  if (form.querySelector('.con-error')) return; // la API vuelve a validar: es la fuente de verdad
  try {
    const r = cliente ? await api.actualizarCliente(cliente.id, nombre, domicilio) : await api.crearCliente(nombre, domicilio);
    cerrar();
    aviso(`Cliente ${r.id} ${cliente ? 'actualizado' : 'agregado'}: ${r.nombre} (${r.domicilio}).`);
    await recargar();
  } catch (error) {
    errorDeApi(form, error);
  }
}

async function eliminar(c) {
  const ok = await confirmar('Eliminar cliente', `¿Eliminar al cliente ${c.id} (${c.nombre})? Solo es posible si no tiene pedidos activos.`, 'Eliminar');
  if (!ok) return;
  const r = await intentar(() => api.eliminarCliente(c.id));
  if (!r) return;
  aviso(`Cliente ${c.id} eliminado.`);
  await recargar();
}
