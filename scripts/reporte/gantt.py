#!/usr/bin/env python3
"""Cronograma (seccion 06): plan contra ejecucion real.

Lee docs/reporte/supuestos/cronograma.json (plan) y supuestos/costo_beneficio.json (horas por fase y rol), y toma las
fechas REALES de git log: cada commit cubre el intervalo desde el commit anterior del repositorio hasta su propia fecha.
Escribe docs/reporte/img/generadas/gantt.png (plan y real superpuestos, hitos como rombos, y un acercamiento a las horas
reales) y docs/reporte/generado/cronograma.md (tablas de plan contra real y de horas).

Uso: python3 scripts/reporte/gantt.py
"""

import json
import os
import subprocess
from datetime import datetime, timedelta

import matplotlib

matplotlib.use("Agg")
import matplotlib.dates as mdates  # noqa: E402
import matplotlib.pyplot as plt  # noqa: E402

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
R = os.path.join(RAIZ, "docs", "reporte")
MINIMO = timedelta(minutes=12)
with open(os.path.join(R, "datos.json"), encoding="utf-8") as _archivo:
    ALUMNO = json.load(_archivo)["alumno"]


def commits():
    salida = subprocess.run(["git", "log", "--date=iso-strict", "--format=%h|%ad|%s"], cwd=RAIZ, check=True, capture_output=True, text=True).stdout
    lista = []
    for linea in reversed(salida.strip().splitlines()):
        corto, fecha, asunto = linea.split("|", 2)
        lista.append((corto, datetime.fromisoformat(fecha).replace(tzinfo=None), asunto))
    return lista


def intervalos(fase, historia):
    """Intervalo real (inicio, fin, commit) de cada commit de la fase: desde el commit anterior del repositorio hasta el
    propio. El primer commit del repositorio no tiene anterior: su intervalo es solo el instante del commit."""
    indice = {c: i for i, (c, _, _) in enumerate(historia)}
    tramos = []
    for c in fase["commits"]:
        if c not in indice:
            raise SystemExit(f"El commit {c} de {fase['id']} no existe en git log")
        i = indice[c]
        fin = historia[i][1]
        inicio = historia[i - 1][1] if i > 0 else fin
        tramos.append((inicio, fin, c))
    return tramos


def dia(texto, fin=False):
    d = datetime.fromisoformat(texto)
    return d + timedelta(days=1) if fin else d


def grafica(fases, historia, ruta):
    fig, (arriba, abajo) = plt.subplots(2, 1, figsize=(10, 7.8), dpi=150, gridspec_kw={"height_ratios": [1.15, 1]})
    for eje, acercar in ((arriba, False), (abajo, True)):
        for y, f in enumerate(fases):
            fila = len(fases) - 1 - y
            if f["inicio"] and not acercar:
                ini, fin = dia(f["inicio"]), dia(f["fin"], True)
                eje.barh(fila + 0.18, fin - ini, left=ini, height=0.34, color="#b7c9ee", edgecolor="#1f5fd6", label="Planeado" if y == 0 else None)
                eje.plot(fin, fila + 0.18, marker="D", color="#1f5fd6", markersize=6)
            tramos = intervalos(f, historia)
            eje.broken_barh([(t[1] - max(t[1] - t[0], MINIMO), max(t[1] - t[0], MINIMO)) for t in tramos], (fila - 0.36, 0.34), facecolors="#e8710a", label="Real (git log)" if y == 0 else None)
            fin_real = max(t[1] for t in tramos)
            eje.plot(fin_real, fila - 0.19, marker="D", color="#8a3f00", markersize=6)
        eje.set_yticks(range(len(fases)))
        eje.set_yticklabels([f"{f['id']} {f['nombre']}" for f in reversed(fases)], fontsize=8)
        eje.grid(axis="x", alpha=0.3)
    arriba.set_xlim(datetime(2026, 11, 27), datetime(2026, 12, 3))
    arriba.xaxis.set_major_locator(mdates.DayLocator())
    arriba.xaxis.set_major_formatter(mdates.DateFormatter("%d/%m"))
    arriba.set_title("Plan (27/11 a 02/12) contra ejecución real; rombos = hitos (entregable de cada fase)", fontsize=10)
    arriba.legend(loc="lower left", fontsize=8)
    abajo.set_xlim(historia[0][1] - timedelta(minutes=30), historia[-1][1] + timedelta(minutes=30))
    abajo.xaxis.set_major_locator(mdates.HourLocator(interval=2))
    abajo.xaxis.set_major_formatter(mdates.DateFormatter("%d/%m %H:%M"))
    abajo.tick_params(axis="x", labelsize=7)
    abajo.set_title("Acercamiento a la ejecución real (cada barra va del commit anterior al commit de la fase)", fontsize=10)
    fig.tight_layout()
    fig.savefig(ruta)
    plt.close(fig)


def fmt(d):
    return d.strftime("%d/%m/%Y %H:%M")


def tablas(fases, historia, horas):
    plan = ["| Fase | Plan | Real (primer intervalo a último commit) | Commits | Entregable | Depende de |",
            "|------------------|---------|---------------------|-------------|--------------------|-------|"]
    for f in fases:
        tramos = intervalos(f, historia)
        ini, fin = min(t[0] for t in tramos), max(t[1] for t in tramos)
        p = f"{dia(f['inicio']):%d/%m} a {dia(f['fin']):%d/%m}" if f["inicio"] else "No planeada"
        plan.append(f"| {f['id']} {f['nombre']} | {p} | {fmt(ini)} a {fmt(fin)} | {', '.join('`' + c + '`' for c in f['commits'])} | "
                    f"{f['entregable']} | {', '.join(f['depende']) or '—'} |")
    actividades = [f"| Fase | Rol A (responsable: {ALUMNO}) | Rol B (responsable: {ALUMNO}) |", "|------|------------------------------------------|------------------------------------------|"] + [f"| {f['id']} | {f['A']} | {f['B']} |" for f in fases]
    filas = ["| Fase | Horas rol A | Horas rol B | Total |", "|---|---:|---:|---:|"]
    for h in horas:
        filas.append(f"| {h['fase']} | {h['A']} | {h['B']} | {h['A'] + h['B']} |")
    ta, tb = sum(h["A"] for h in horas), sum(h["B"] for h in horas)
    filas.append(f"| **Total** | **{ta}** | **{tb}** | **{ta + tb}** |")
    return ("\n".join(plan) + "\n\n: Plan contra ejecución real por fase (fechas reales de git log). {#tbl:plan-real}\n\n"
            + "\n".join(actividades) + "\n\n: Actividades de los roles A y B por fase (ambos los asumió el mismo alumno). {#tbl:actividades}\n\n"
            + "\n".join(filas) + "\n\n: Horas estimadas por fase y rol (supuesto de planeación, docs/reporte/supuestos/costo_beneficio.json). {#tbl:horas}\n")


def main():
    with open(os.path.join(R, "supuestos", "cronograma.json"), encoding="utf-8") as archivo:
        fases = json.load(archivo)["fases"]
    with open(os.path.join(R, "supuestos", "costo_beneficio.json"), encoding="utf-8") as archivo:
        horas = json.load(archivo)["desarrollo"]["horas_por_fase"]["fases"]
    historia = commits()
    os.makedirs(os.path.join(R, "img", "generadas"), exist_ok=True)
    grafica(fases, historia, os.path.join(R, "img", "generadas", "gantt.png"))
    with open(os.path.join(R, "generado", "cronograma.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/reporte/gantt.py (plan: supuestos/cronograma.json; real: git log). No editar a mano. -->\n\n"
                      + tablas(fases, historia, horas))
    total = historia[-1][1] - historia[0][1]
    print(f"  commits: {len(historia)}, del {fmt(historia[0][1])} al {fmt(historia[-1][1])} ({total.total_seconds() / 3600:.1f} h de calendario)")
    for f in fases:
        tramos = intervalos(f, historia)
        trabajo = sum((t[1] - t[0] for t in tramos), timedelta())
        print(f"  {f['id']}: real {fmt(min(t[0] for t in tramos))} a {fmt(max(t[1] for t in tramos))}, "
              f"{trabajo.total_seconds() / 3600:.2f} h entre commits; plan {f['inicio']} a {f['fin']}")


if __name__ == "__main__":
    main()
