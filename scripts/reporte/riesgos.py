#!/usr/bin/env python3
"""Matriz de riesgos (seccion 05) desde docs/reporte/datos/riesgos.json.

Escribe docs/reporte/generado/riesgos.md (tabla con nivel y semaforo, evidencia y riesgo residual) y
docs/reporte/img/generadas/matriz_riesgos.png (mapa de calor 5x5 con los IDs en su celda).
Niveles: bajo 1-6, medio 8-12, alto 15-25.

Uso: python3 scripts/reporte/riesgos.py
"""

import json
import os

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
from matplotlib.colors import ListedColormap  # noqa: E402

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
R = os.path.join(RAIZ, "docs", "reporte")


def nivel(p, i):
    n = p * i
    return n, ("Alto" if n >= 15 else "Medio" if n >= 8 else "Bajo")


SEMAFORO = {"Alto": "[ROJO]", "Medio": "[AMARILLO]", "Bajo": "[VERDE]"}


def evidencia(r):
    partes = [f"`{a}`" for a in r["archivos"]] + [f"prueba `{p}`" for p in r["pruebas"]] + [f"commit `{c}`" for c in r["commits"]]
    return "; ".join(partes) if partes else "—"


def tabla(riesgos):
    """Dos tablas: la matriz (niveles inicial y residual) y la respuesta (estrategia, accion y evidencia)."""
    matriz = ["| ID | Riesgo | Categoría | P | I | Nivel | Residual (P × I) |", "|------|------------------------------|----------|----:|----:|----------|---------------------------|"]
    respuesta = ["| ID | Estrategia y acción | Evidencia en el repositorio |", "|------|----------------------------------------------|--------------------------------------------|"]
    for r in riesgos:
        n, s = nivel(r["p"], r["i"])
        rn, rs = nivel(r["residual"]["p"], r["residual"]["i"])
        nota = f" {r['residual']['nota']}" if r["residual"]["nota"] else ""
        matriz.append(f"| {r['id']} | {r['descripcion']} | {r['categoria']} | {r['p']} | {r['i']} | **{n} {s}** | "
                      f"{r['residual']['p']} × {r['residual']['i']} = {rn} {rs}.{nota} |")
        respuesta.append(f"| {r['id']} | **{r['estrategia']}.** {r['accion']} | {evidencia(r)} |")
    return ("\n".join(matriz) + "\n\n: Matriz de riesgos cuantificada: nivel inicial y residual (fuente: docs/reporte/datos/riesgos.json). {#tbl:riesgos}\n\n"
            + "\n".join(respuesta) + "\n\n: Estrategia, acción y evidencia de cada riesgo. {#tbl:riesgos-respuesta}\n")


def mapa(riesgos, ruta):
    fondo = [[nivel(p, i)[0] for i in range(1, 6)] for p in range(1, 6)]
    colores = [[0 if v <= 6 else 1 if v <= 12 else 2 for v in fila] for fila in fondo]
    fig, eje = plt.subplots(figsize=(6.4, 5.6), dpi=150)
    eje.imshow(colores, origin="lower", cmap=ListedColormap(["#c8e6c9", "#fff3b0", "#f4b4b0"]), extent=(0.5, 5.5, 0.5, 5.5))
    celdas = {}
    for r in riesgos:
        celdas.setdefault((r["p"], r["i"]), []).append(r["id"])
    for (p, i), ids in celdas.items():
        eje.text(i, p, "\n".join(ids), ha="center", va="center", fontsize=9, fontweight="bold")
    for p in range(1, 6):
        for i in range(1, 6):
            eje.text(i + 0.42, p - 0.38, str(p * i), ha="right", va="bottom", fontsize=6.5, color="#555555")
    eje.set_xticks(range(1, 6))
    eje.set_yticks(range(1, 6))
    eje.set_xlabel("Impacto (1-5)")
    eje.set_ylabel("Probabilidad (1-5)")
    eje.set_title("Mapa de calor de riesgos (nivel = P × I)")
    for x in range(1, 5):
        eje.axvline(x + 0.5, color="white", linewidth=1.5)
        eje.axhline(x + 0.5, color="white", linewidth=1.5)
    fig.tight_layout()
    fig.savefig(ruta)
    plt.close(fig)


def main():
    with open(os.path.join(R, "datos", "riesgos.json"), encoding="utf-8") as archivo:
        riesgos = json.load(archivo)["riesgos"]
    os.makedirs(os.path.join(R, "generado"), exist_ok=True)
    with open(os.path.join(R, "generado", "riesgos.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/reporte/riesgos.py desde docs/reporte/datos/riesgos.json. No editar a mano. -->\n\n" + tabla(riesgos))
    mapa(riesgos, os.path.join(R, "img", "generadas", "matriz_riesgos.png"))
    conteo = {"Alto": 0, "Medio": 0, "Bajo": 0}
    for r in riesgos:
        n, s = nivel(r["p"], r["i"])
        rn, rs = nivel(r["residual"]["p"], r["residual"]["i"])
        conteo[s] += 1
        print(f"  {r['id']} {SEMAFORO[s]:10s} {n:2d} {s:5s} -> residual {rn:2d} {rs:5s} | {r['descripcion']}")
    print(f"  riesgos: {len(riesgos)} (alto {conteo['Alto']}, medio {conteo['Medio']}, bajo {conteo['Bajo']})")


if __name__ == "__main__":
    main()
