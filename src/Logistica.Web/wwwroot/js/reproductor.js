// Reproductor de trazas del monticulo: recorre los estados que calculo C# (Estados[k] antes del paso k) y anima
// cada intercambio. Controles: Reproducir, Pausa, Paso siguiente y Velocidad.
import { el } from './ui.js';
import { dibujarMonticulo, animarIntercambio } from './monticulo.js';

const DURACION_BASE_MS = 750;

export class Reproductor {
  constructor(lienzo, estadoTexto) {
    this.lienzo = lienzo;
    this.estadoTexto = estadoTexto;
    this.cuadros = [];
    this.actual = 0;
    this.velocidad = 1;
    this.reproduciendo = false;
    this.ocupado = false;
    this.botonReproducir = el('button', { clase: 'boton primario', type: 'button', onclick: () => this.reproducir() }, '▶ Reproducir');
    this.botonPausa = el('button', { clase: 'boton', type: 'button', onclick: () => this.pausar() }, '⏸ Pausa');
    this.botonPaso = el('button', { clase: 'boton', type: 'button', onclick: () => this.pasoManual() }, '⏭ Paso siguiente');
    const selector = el('select', { clase: 'campo', style: 'width:auto', onchange: (e) => { this.velocidad = Number(e.target.value); } },
      ['0.5', '1', '2', '4'].map((v) => el('option', { value: v, selected: v === '1' }, `${v}×`)));
    this.controles = el('div', { clase: 'controles' }, this.botonReproducir, this.botonPausa, this.botonPaso, el('label', {}, 'Velocidad', selector));
    this.actualizarBotones();
  }

  // Muestra un estado fijo (sin traza): el monticulo actual.
  mostrarEstado(estado, mensaje) {
    this.pausar();
    this.cuadros = [];
    this.lienzo.replaceChildren(dibujarMonticulo(estado));
    this.estadoTexto.replaceChildren(mensaje);
    this.actualizarBotones();
  }

  // Carga trazas [{ operacion, folio, pasos, estados }] y empieza a reproducir.
  cargar(trazas) {
    this.pausar();
    this.trazas = trazas;
    this.cuadros = [];
    trazas.forEach((traza, t) => {
      traza.pasos.forEach((_, k) => this.cuadros.push({ t, k }));
      this.cuadros.push({ t, k: traza.pasos.length });
    });
    this.actual = 0;
    this.dibujar();
    if (this.cuadros.length > 1) this.reproducir();
  }

  dibujar() {
    const { t, k } = this.cuadros[this.actual];
    const traza = this.trazas[t];
    const paso = traza.pasos[k] || null;
    const estado = traza.estados[k];
    const nuevo = traza.operacion === 'Encolar' && k === 0 ? estado.length - 1 : -1;
    this.lienzo.replaceChildren(dibujarMonticulo(estado, paso, nuevo));
    const verbo = traza.operacion === 'Encolar' ? 'Encolar' : 'Desencolar';
    const descripcion = paso
      ? `paso ${k + 1} de ${traza.pasos.length}: ${paso.tipo === 'Comparar' ? 'comparar' : 'intercambiar'} posiciones ${paso.i} y ${paso.j}`
      : 'terminado';
    this.estadoTexto.replaceChildren(
      el('strong', {}, `Operación ${t + 1} de ${this.trazas.length}: ${verbo} folio ${traza.folio}`), ` · ${descripcion}`);
    this.actualizarBotones();
  }

  async avanzar() {
    if (this.ocupado || this.actual >= this.cuadros.length - 1) return false;
    this.ocupado = true;
    const { t, k } = this.cuadros[this.actual];
    const paso = this.trazas[t].pasos[k];
    if (paso && paso.tipo === 'Intercambiar') {
      const svgActual = this.lienzo.firstChild;
      await animarIntercambio(svgActual, this.trazas[t].estados[k].length, paso.i, paso.j, DURACION_BASE_MS / this.velocidad);
    }
    this.actual++;
    this.dibujar();
    this.ocupado = false;
    return true;
  }

  async reproducir() {
    if (this.reproduciendo || this.cuadros.length === 0) return;
    if (this.actual >= this.cuadros.length - 1) {
      this.actual = 0;
      this.dibujar();
    }
    this.reproduciendo = true;
    this.actualizarBotones();
    while (this.reproduciendo) {
      await new Promise((r) => setTimeout(r, DURACION_BASE_MS / this.velocidad));
      if (!this.reproduciendo) break;
      if (!(await this.avanzar())) this.reproduciendo = false;
    }
    this.actualizarBotones();
  }

  pausar() {
    this.reproduciendo = false;
    this.actualizarBotones();
  }

  async pasoManual() {
    this.pausar();
    await this.avanzar();
  }

  actualizarBotones() {
    const hayTraza = this.cuadros.length > 1;
    this.botonReproducir.disabled = !hayTraza || this.reproduciendo;
    this.botonPausa.disabled = !this.reproduciendo;
    this.botonPaso.disabled = !hayTraza || this.actual >= this.cuadros.length - 1;
  }
}
