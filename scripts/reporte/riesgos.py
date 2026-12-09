#!/usr/bin/env python3
"""Matriz de riesgos (seccion 05) desde docs/reporte/datos/riesgos.json.

Escribe docs/reporte/generado/riesgos.md (tabla con nivel y semaforo, evidencia y riesgo residual) y
docs/reporte/img/generadas/matriz_riesgos.png (mapa de calor 5x5 con los IDs en su celda).
Niveles: bajo 1-6, medio 8-12, alto 15-25.

Uso: python3 scripts/reporte/riesgos.py
"""

import json
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "diagramas"))
import estilo as e  # noqa: E402

R = e.REPORTE


def nivel(p, i):
    n = p * i
    return n, ("Alto" if n >= 15 else "Medio" if n >= 8 else "Bajo")


SEMAFORO = {"Alto": "[ROJO]", "Medio": "[AMARILLO]", "Bajo": "[VERDE]"}


def evidencia(r):
    partes = [f"`{a}`" for a in r["archivos"]] + [f"prueba `{p}`" for p in r["pruebas"]] + [f"commit `{c}`" for c in r["commits"]]
    return "; ".join(partes) if partes else "—"


def tabla(riesgos):
    """El registro de riesgos en cuatro tablas (una sola seria ilegible al ancho de pagina): identificacion, analisis,
    respuesta y evidencia con riesgo residual."""
    ident = ["| ID | Riesgo | Categoría | Causa | Evento | Consecuencia |", "|----|--------------|-----------|------------|------------|--------------|"]
    analisis = ["| ID | P | I | Exposición | Nivel | Disparador |", "|----|---:|---:|-----------:|--------|------------------------------|"]
    respuesta = ["| ID | Estrategia | Plan de mitigación | Plan de contingencia | Responsable |", "|----|-----------|------------------------|------------------|-------------|"]
    residual = ["| ID | Evidencia en el repositorio | Residual (P × I) |", "|----|------------------------------|--------------------|"]
    for r in riesgos:
        n, s = nivel(r["p"], r["i"])
        rn, rs = nivel(r["residual"]["p"], r["residual"]["i"])
        nota = f" {r['residual']['nota']}" if r["residual"]["nota"] else ""
        ident.append(f"| {r['id']} | {r['descripcion']} | {r['categoria']} | {r['causa']} | {r['evento']} | {r['consecuencia']} |")
        analisis.append(f"| {r['id']} | {r['p']} | {r['i']} | {n} | {s} | {r['disparador']} |")
        respuesta.append(f"| {r['id']} | {r['estrategia']} | {r['accion']} | {r['contingencia']} | {r['responsable']} |")
        residual.append(f"| {r['id']} | {evidencia(r)} | {r['residual']['p']} × {r['residual']['i']} = {rn} {rs}.{nota} |")
    fuente = "(fuente: docs/reporte/datos/riesgos.json)"
    return ("\n".join(ident) + f"\n\n: Registro de riesgos, identificación {fuente}. {{#tbl:riesgos}}\n\n"
            + "\n".join(analisis) + "\n\n: Registro de riesgos, análisis cualitativo y cuantitativo (exposición = P × I; bajo de 1 a 6, medio de 8 a 12, alto de 15 a 25). {#tbl:riesgos-analisis}\n\n"
            + "\n".join(respuesta) + "\n\n: Registro de riesgos, respuesta planificada. {#tbl:riesgos-respuesta}\n\n"
            + "\n".join(residual) + "\n\n: Registro de riesgos, evidencia de la mitigación y riesgo residual. {#tbl:riesgos-residual}\n")


FONDO = {"Bajo": e.VERDE_CLARO, "Medio": e.AMARILLO_CLARO, "Alto": e.ROJO_CLARO}
# Posiciones de hasta 4 IDs dentro de una celda (desplazamientos desde el centro).
LUGARES = [(-0.24, 0.16), (0.24, 0.16), (-0.24, -0.27), (0.24, -0.27)]


def cuadricula(eje):
    for p in range(1, 6):
        for i in range(1, 6):
            eje.add_patch(e.matplotlib_estilo().Rectangle((i - 0.5, p - 0.5), 1, 1, facecolor=FONDO[nivel(p, i)[1]], edgecolor="white", linewidth=2))
            eje.text(i + 0.45, p - 0.45, str(p * i), ha="right", va="bottom", fontsize=8, color="#555555")
    eje.set_xlim(0.5, 5.5)
    eje.set_ylim(0.5, 5.5)
    eje.set_xticks(range(1, 6))
    eje.set_yticks(range(1, 6))
    eje.set_xlabel("Impacto (1 a 5)")
    eje.set_ylabel("Probabilidad (1 a 5)")
    eje.set_aspect("equal")
    for lado in ("top", "right"):
        eje.spines[lado].set_visible(False)


def posiciones(riesgos, clave):
    """Coordenadas de cada riesgo en su celda; si comparten celda se reparten en las 4 posiciones."""
    celdas, lugar = {}, {}
    for r in riesgos:
        p, i = (r["p"], r["i"]) if clave is None else (r[clave]["p"], r[clave]["i"])
        celdas.setdefault((p, i), []).append(r["id"])
    for (p, i), ids in celdas.items():
        for k, ident in enumerate(ids):
            dx, dy = (0, 0) if len(ids) == 1 else LUGARES[k % 4]
            lugar[ident] = (i + dx, p + dy)
    return lugar


def mapa(riesgos, ruta):
    """R1: mapa de calor del riesgo INHERENTE (antes de la respuesta)."""
    plt = e.matplotlib_estilo()
    figura, eje = plt.subplots(figsize=(e.cm(11), e.cm(10)))
    cuadricula(eje)
    for ident, (x, y) in posiciones(riesgos, None).items():
        eje.text(x, y, ident, ha="center", va="center", fontsize=9, fontweight="bold")
    figura.tight_layout()
    e.guardar_matplotlib(figura, os.path.basename(ruta), "scripts/reporte/riesgos.py")


def mapa_residual(riesgos):
    """R2: mapa de calor del riesgo RESIDUAL. Debajo de cada ID va su movimiento: exposicion inherente -> residual."""
    plt = e.matplotlib_estilo()
    figura, eje = plt.subplots(figsize=(e.cm(11), e.cm(10)))
    cuadricula(eje)
    despues = posiciones(riesgos, "residual")
    for r in riesgos:
        x, y = despues[r["id"]]
        eje.text(x, y + 0.07, r["id"], ha="center", va="bottom", fontsize=9, fontweight="bold", zorder=3)
        eje.text(x, y + 0.05, f"{r['p'] * r['i']}→{r['residual']['p'] * r['residual']['i']}", ha="center", va="top", fontsize=8, zorder=3,
                 color="#333333")
    figura.tight_layout()
    e.guardar_matplotlib(figura, "matriz_riesgos_residual.png", "scripts/reporte/riesgos.py")


def pareto(riesgos):
    """R3: Pareto de la exposicion inherente (P x I) con el porcentaje acumulado y la linea del 80 %."""
    plt = e.matplotlib_estilo()
    orden = sorted(riesgos, key=lambda r: -r["p"] * r["i"])
    exposicion = [r["p"] * r["i"] for r in orden]
    total = sum(exposicion)
    acumulado, suma = [], 0
    for x in exposicion:
        suma += x
        acumulado.append(100 * suma / total)
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(8)))
    colores = [FONDO_FUERTE[nivel(r["p"], r["i"])[1]] for r in orden]
    eje.bar(range(len(orden)), exposicion, color=colores)
    eje.set_xticks(range(len(orden)))
    eje.set_xticklabels([r["id"] for r in orden])
    eje.set_ylabel("Exposición inherente (P × I)")
    derecha = eje.twinx()
    derecha.plot(range(len(orden)), acumulado, color=e.NEGRO, marker="o", markersize=3, linewidth=1.2)
    derecha.axhline(80, color=e.GRIS, linestyle="--", linewidth=0.9)
    derecha.text(len(orden) - 0.5, 81.5, "80 %", ha="right", fontsize=8, color="#555555")
    derecha.set_ylim(0, 105)
    derecha.set_ylabel("Porcentaje acumulado")
    derecha.spines["right"].set_visible(True)
    from matplotlib.patches import Patch

    presentes = [n for n in ("Alto", "Medio", "Bajo") if any(nivel(r["p"], r["i"])[1] == n for r in riesgos)]
    eje.legend(handles=[Patch(color=FONDO_FUERTE[n], label=f"nivel {n.lower()}") for n in presentes], loc="upper center", ncol=len(presentes))
    eje.set_ylim(0, max(exposicion) * 1.25)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "pareto_riesgos.png", "scripts/reporte/riesgos.py")
    return orden, acumulado


FONDO_FUERTE = {"Bajo": e.VERDE, "Medio": e.NARANJA, "Alto": e.ROJO}


def main():
    with open(os.path.join(R, "datos", "riesgos.json"), encoding="utf-8") as archivo:
        riesgos = json.load(archivo)["riesgos"]
    os.makedirs(os.path.join(R, "generado"), exist_ok=True)
    with open(os.path.join(R, "generado", "riesgos.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/reporte/riesgos.py desde docs/reporte/datos/riesgos.json. No editar a mano. -->\n\n" + tabla(riesgos))
    mapa(riesgos, os.path.join(R, "img", "generadas", "matriz_riesgos.png"))
    mapa_residual(riesgos)
    orden, acumulado = pareto(riesgos)
    vitales = next(k for k, a in enumerate(acumulado) if a >= 80) + 1
    conteo = {"Alto": 0, "Medio": 0, "Bajo": 0}
    for r in riesgos:
        n, s = nivel(r["p"], r["i"])
        rn, rs = nivel(r["residual"]["p"], r["residual"]["i"])
        conteo[s] += 1
        print(f"  {r['id']} {SEMAFORO[s]:10s} {n:2d} {s:5s} -> residual {rn:2d} {rs:5s} | {r['descripcion']}")
    residual = {"Alto": 0, "Medio": 0, "Bajo": 0}
    for r in riesgos:
        residual[nivel(r["residual"]["p"], r["residual"]["i"])[1]] += 1
    print(f"  Pareto: {vitales} de {len(riesgos)} riesgos suman el {acumulado[vitales - 1]:.1f} % de la exposicion ({', '.join(r['id'] for r in orden[:vitales])})")
    print(f"  residual: alto {residual['Alto']}, medio {residual['Medio']}, bajo {residual['Bajo']}")
    print(f"  riesgos: {len(riesgos)} (alto {conteo['Alto']}, medio {conteo['Medio']}, bajo {conteo['Bajo']})")


if __name__ == "__main__":
    main()
