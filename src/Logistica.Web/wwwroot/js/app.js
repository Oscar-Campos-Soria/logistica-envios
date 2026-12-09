// Enrutamiento por hash (#/dashboard, #/despacho, #/auditoria) y encabezado comun.
import { api } from './api.js';
import { aviso, intentar } from './ui.js';
import * as dashboard from './paginas/dashboard.js';
import * as despacho from './paginas/despacho.js';
import * as auditoria from './paginas/auditoria.js';
import * as red from './paginas/red.js';
import * as flota from './paginas/flota.js';
import * as pedidos from './paginas/pedidos.js';
import * as clientes from './paginas/clientes.js';

const paginas = { dashboard, pedidos, clientes, despacho, red, flota, auditoria };
const contenido = document.getElementById('contenido');
let paginaActual = null;

function rutaActual() {
  const nombre = location.hash.replace(/^#\/?/, '');
  return paginas[nombre] ? nombre : 'dashboard';
}

async function mostrar() {
  const nombre = rutaActual();
  if (paginaActual && paginaActual.salir) paginaActual.salir();
  paginaActual = paginas[nombre];
  for (const enlace of document.querySelectorAll('.menu a')) {
    enlace.classList.toggle('activo', enlace.dataset.ruta === nombre);
  }
  document.getElementById('titulo').textContent = paginaActual.titulo;
  contenido.replaceChildren();
  await intentar(() => paginaActual.mostrar(contenido));
}

async function actualizarSesion() {
  const sesion = await intentar(() => api.sesion());
  if (!sesion) return;
  document.getElementById('sesion').textContent = `Semilla ${sesion.semilla} · buffer ${sesion.tipoBuffer}`;
  document.getElementById('tipo-buffer').value = sesion.tipoBuffer;
}

document.getElementById('reiniciar').addEventListener('click', async () => {
  const buffer = document.getElementById('tipo-buffer').value;
  const sesion = await intentar(() => api.reiniciar(null, buffer));
  if (!sesion) return;
  aviso(`Datos reiniciados: semilla ${sesion.semilla}, buffer ${sesion.tipoBuffer}.`);
  await actualizarSesion();
  await mostrar();
});

window.addEventListener('hashchange', mostrar);
if (!location.hash) location.hash = '#/dashboard';
actualizarSesion();
mostrar();
