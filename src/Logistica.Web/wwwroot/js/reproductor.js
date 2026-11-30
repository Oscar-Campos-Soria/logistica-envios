// Reproductor generico de trazas: recorre cuadros 0..total-1 que calculo C# y los dibuja con las funciones que recibe.
// Controles: Reproducir, Pausa, Paso siguiente y Velocidad. Lo usan el montículo (despacho) y Dijkstra (red).
import { el } from './ui.js';

export const DURACION_BASE_MS = 750;

export class Reproductor {
  constructor() {
    this.total = 0;
    this.actual = 0;
    this.velocidad = 1;
    this.reproduciendo = false;
    this.ocupado = false;
    this.generacion = 0;
    this.dibujar = () => {};
    this.transicion = null;
    this.botonReproducir = el('button', { clase: 'boton primario', type: 'button', onclick: () => this.reproducir() }, '▶ Reproducir');
    this.botonPausa = el('button', { clase: 'boton', type: 'button', onclick: () => this.pausar() }, '⏸ Pausa');
    this.botonPaso = el('button', { clase: 'boton', type: 'button', onclick: () => this.pasoManual() }, '⏭ Paso siguiente');
    const selector = el('select', { clase: 'campo', style: 'width:auto', onchange: (e) => { this.velocidad = Number(e.target.value); } },
      ['0.5', '1', '2', '4'].map((v) => el('option', { value: v, selected: v === '1' }, `${v}×`)));
    this.controles = el('div', { clase: 'controles' }, this.botonReproducir, this.botonPausa, this.botonPaso, el('label', {}, 'Velocidad', selector));
    this.actualizarBotones();
  }

  // Duracion de una animacion a la velocidad elegida.
  get duracion() {
    return DURACION_BASE_MS / this.velocidad;
  }

  // total: cuadros; dibujar(k): pinta el cuadro k; transicion(k): promesa que anima el paso de k a k+1 (opcional).
  cargar(total, dibujar, transicion = null, reproducirYa = true) {
    this.pausar();
    this.generacion++;
    this.total = total;
    this.actual = 0;
    this.dibujar = dibujar;
    this.transicion = transicion;
    this.ocupado = false;
    this.dibujar(0);
    this.actualizarBotones();
    if (reproducirYa && total > 1) this.reproducir();
  }

  // Muestra un dibujo fijo sin traza.
  fijo(dibujar) {
    this.cargar(1, dibujar, null, false);
  }

  async avanzar() {
    if (this.ocupado || this.actual >= this.total - 1) return false;
    const generacion = this.generacion;
    this.ocupado = true;
    if (this.transicion) await this.transicion(this.actual);
    if (generacion !== this.generacion) return false; // se cargo otra traza mientras animaba
    this.actual++;
    this.dibujar(this.actual);
    this.ocupado = false;
    this.actualizarBotones();
    return true;
  }

  async reproducir() {
    if (this.reproduciendo || this.total <= 1) return;
    if (this.actual >= this.total - 1) {
      this.actual = 0;
      this.dibujar(0);
    }
    const generacion = this.generacion;
    this.reproduciendo = true;
    this.actualizarBotones();
    while (this.reproduciendo && generacion === this.generacion) {
      await new Promise((r) => setTimeout(r, this.duracion));
      if (!this.reproduciendo || generacion !== this.generacion) break;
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
    const hayTraza = this.total > 1;
    this.botonReproducir.disabled = !hayTraza || this.reproduciendo;
    this.botonPausa.disabled = !this.reproduciendo;
    this.botonPaso.disabled = !hayTraza || this.actual >= this.total - 1;
  }
}
