#!/usr/bin/env python3
"""Cronograma (seccion 06): ruta critica (PERT/CPM), Gantt planeado contra real y matriz RACI.

Lee docs/reporte/supuestos/cronograma.json (plan, dependencias, RACI) y supuestos/costo_beneficio.json (horas estimadas
por fase y rol, que son las duraciones del CPM), y toma las fechas REALES de git log: cada commit cubre el intervalo
desde el commit anterior del repositorio hasta su propia fecha. Escribe:
  - docs/reporte/diagramas/pert.dot (G2: red de actividades con ES/EF/LS/LF y holgura; la ruta critica en rojo)
  - docs/reporte/img/generadas/gantt.png (G3: plan contra real con dependencias, hitos y ruta critica; abajo, las horas reales)
  - docs/reporte/img/generadas/raci.png (G4: matriz RACI por fase)
  - docs/reporte/generado/cronograma.md (tablas de CPM, plan contra real con desviacion en dias, actividades, RACI y horas)

Uso: python3 scripts/reporte/gantt.py
"""

import json
import os
import subprocess
import sys
from datetime import datetime, timedelta

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "diagramas"))
import estilo as e  # noqa: E402

RAIZ = e.RAIZ
R = e.REPORTE
MINIMO = timedelta(minutes=12)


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


def cpm(fases, horas):
    """Metodo de la ruta critica con las horas estimadas de cada fase como duracion. Devuelve {id: datos} y la duracion."""
    duracion = {f["id"]: h["A"] + h["B"] for f, h in zip(fases, horas)}
    datos = {}
    for f in fases:  # las fases estan en orden topologico (cada una depende de anteriores)
        es = max((datos[d]["EF"] for d in f["depende"]), default=0)
        datos[f["id"]] = {"D": duracion[f["id"]], "ES": es, "EF": es + duracion[f["id"]]}
    total = max(x["EF"] for x in datos.values())
    for f in reversed(fases):
        sucesores = [g for g in fases if f["id"] in g["depende"]]
        lf = min((datos[g["id"]]["LS"] for g in sucesores), default=total)
        datos[f["id"]].update(LF=lf, LS=lf - datos[f["id"]]["D"])
        datos[f["id"]]["H"] = datos[f["id"]]["LS"] - datos[f["id"]]["ES"]
    return datos, total


def critica(fases, datos):
    return [f["id"] for f in fases if datos[f["id"]]["H"] == 0]


def pert(fases, datos):
    """G2: red de actividades en los nodos (AON). Cada nodo: ES | D | EF arriba, LS | H | LF abajo."""
    rojos = set(critica(fases, datos))
    lineas = [e.dot_cabecera("PERT", "LR", ", nodesep=0.2, ranksep=0.28"),
              '  inicio [shape=circle, width=0.45, fixedsize=true, label="Inicio", fontsize=8, style=filled, fillcolor="#EBEBEB"];',
              '  fin [shape=circle, width=0.45, fixedsize=true, label="Fin", fontsize=8, style=filled, fillcolor="#EBEBEB"];']
    for f in fases:
        d = datos[f["id"]]
        borde = e.ROJO if f["id"] in rojos else e.AZUL
        nombre = "<br/>".join(e.html(t) for t in partir(f["nombre"], 15))
        lineas.append(
            f'  "{f["id"]}" [shape=none, margin=0, fontsize=8, label=<<table border="1" cellborder="1" cellspacing="0" cellpadding="2" color="{borde}">'
            f'<tr><td>{d["ES"]}</td><td>{d["D"]} h</td><td>{d["EF"]}</td></tr>'
            f'<tr><td colspan="3" bgcolor="{e.ROJO_CLARO if f["id"] in rojos else e.AZUL_CLARO}"><b>{f["id"]}</b><br/>{nombre}</td></tr>'
            f'<tr><td>{d["LS"]}</td><td>H = {d["H"]}</td><td>{d["LF"]}</td></tr></table>>];')
    sin_sucesor = {f["id"] for f in fases} - {d for f in fases for d in f["depende"]}
    for f in fases:
        for d in f["depende"] or ["inicio"]:
            rojo = d in rojos and f["id"] in rojos or (d == "inicio" and f["id"] in rojos)
            lineas.append(f'  "{d}" -> "{f["id"]}" [color="{e.ROJO if rojo else "#555555"}", penwidth={2.0 if rojo else 1.0}];')
    for f in sin_sucesor:
        rojo = f in rojos
        lineas.append(f'  "{f}" -> fin [color="{e.ROJO if rojo else "#555555"}", penwidth={2.0 if rojo else 1.0}];')
    lineas.append("}")
    e.escribir_dot("pert.dot", "\n".join(lineas) + "\n")


def partir(texto, ancho):
    filas, actual = [], ""
    for palabra in texto.split():
        if actual and len(actual) + 1 + len(palabra) > ancho:
            filas.append(actual)
            actual = palabra
        else:
            actual = f"{actual} {palabra}".strip()
    return filas + [actual]


def gantt(fases, historia, datos, ruta):
    """G3: arriba, plan (azul; contorno rojo si la fase es critica) contra real (naranja), flechas de dependencia del fin de
    cada predecesora al inicio de la sucesora y rombos de hito al fin real; abajo, acercamiento a las horas reales."""
    plt = e.matplotlib_estilo()
    import matplotlib.dates as mdates
    from matplotlib.lines import Line2D
    from matplotlib.patches import Patch

    rojos = set(critica(fases, datos))
    figura, (arriba, abajo) = plt.subplots(2, 1, figsize=(e.cm(16), e.cm(15)), gridspec_kw={"height_ratios": [1.1, 1]})
    fila = {f["id"]: len(fases) - 1 - i for i, f in enumerate(fases)}
    for eje, acercar in ((arriba, False), (abajo, True)):
        for f in fases:
            y = fila[f["id"]]
            if f["inicio"] and not acercar:
                ini, fin = dia(f["inicio"]), dia(f["fin"], True)
                eje.barh(y + 0.2, fin - ini, left=ini, height=0.34, color=e.AZUL_CLARO,
                         edgecolor=e.ROJO if f["id"] in rojos else e.AZUL, linewidth=1.8 if f["id"] in rojos else 0.9)
            tramos = intervalos(f, historia)
            eje.broken_barh([(t[1] - max(t[1] - t[0], MINIMO), max(t[1] - t[0], MINIMO)) for t in tramos], (y - 0.38, 0.34),
                            facecolors=e.NARANJA)
            eje.plot(max(t[1] for t in tramos), y - 0.21, marker="D", color="#8a3f00", markersize=5)
        eje.set_yticks(range(len(fases)))
        eje.set_yticklabels([f"{f['id']} {f['nombre']}" for f in reversed(fases)])
        eje.grid(axis="x", alpha=0.3)
    for f in fases:  # dependencias del plan
        if not f["inicio"]:
            continue
        for d in f["depende"]:
            previa = next(g for g in fases if g["id"] == d)
            arriba.annotate("", xy=(dia(f["inicio"]), fila[f["id"]] + 0.2), xytext=(dia(previa["fin"], True), fila[d] + 0.2),
                            arrowprops={"arrowstyle": "->", "color": e.ROJO if d in rojos and f["id"] in rojos else "#666666",
                                        "linewidth": 0.8, "connectionstyle": "angle,angleA=0,angleB=90,rad=0"})
    arriba.set_xlim(datetime(2026, 11, 27), datetime(2026, 12, 3))
    arriba.xaxis.set_major_locator(mdates.DayLocator())
    arriba.xaxis.set_major_formatter(mdates.DateFormatter("%d/%m"))
    arriba.legend(handles=[Patch(facecolor=e.AZUL_CLARO, edgecolor=e.AZUL, label="Planeado"),
                           Patch(facecolor=e.AZUL_CLARO, edgecolor=e.ROJO, linewidth=1.8, label="Planeado, ruta crítica"),
                           Patch(color=e.NARANJA, label="Real (git log)"),
                           Line2D([], [], marker="D", color="#8a3f00", linestyle="none", label="Hito (fin real)")],
                  loc="lower left", ncol=1, fontsize=8)
    # el acercamiento cubre solo los commits de las fases (un commit posterior de trabajo en curso no alarga el eje)
    ultimo = max(t[1] for f in fases for t in intervalos(f, historia))
    abajo.set_xlim(historia[0][1] - timedelta(minutes=30), ultimo + timedelta(minutes=30))
    abajo.xaxis.set_major_locator(mdates.HourLocator(interval=3))
    abajo.xaxis.set_major_formatter(mdates.DateFormatter("%d/%m\n%H:%M"))
    abajo.set_xlabel("Ejecución real (cada barra va del commit anterior al commit de la fase)")
    figura.tight_layout()
    e.guardar_matplotlib(figura, os.path.basename(ruta), "scripts/reporte/gantt.py")


def raci(fases, participantes):
    """G4: matriz RACI (fases por participantes)."""
    plt = e.matplotlib_estilo()
    colores = {"R/A": e.AZUL, "R": e.CELESTE, "A": e.AZUL, "C": e.NARANJA_CLARO, "I": e.GRIS_CLARO}
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(8.5)))
    for i, f in enumerate(fases):
        for j, valor in enumerate(f["raci"]):
            y = len(fases) - 1 - i
            eje.add_patch(plt.Rectangle((j, y), 1, 1, facecolor=colores[valor], edgecolor="white", linewidth=2))
            eje.text(j + 0.5, y + 0.5, valor, ha="center", va="center", fontsize=9, fontweight="bold",
                     color="white" if valor in ("R/A", "A") else e.NEGRO)
    eje.set_xlim(0, len(participantes))
    eje.set_ylim(0, len(fases))
    eje.set_xticks([j + 0.5 for j in range(len(participantes))])
    eje.set_xticklabels([p.replace(", ", ",\n").replace(" (ingeniería de software)", "\n(ingeniería\nde software)")
                         .replace("Docente de ", "Docente de\n").replace(" de Datos", "\nde Datos").replace(" de Software", "\nde Software")
                         for p in participantes])
    eje.xaxis.tick_top()
    eje.set_yticks([i + 0.5 for i in range(len(fases))])
    eje.set_yticklabels([f"{f['id']} {f['nombre']}" for f in reversed(fases)])
    for lado in ("top", "right", "bottom", "left"):
        eje.spines[lado].set_visible(False)
    eje.tick_params(length=0)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "raci.png", "scripts/reporte/gantt.py")


def fmt(d):
    return d.strftime("%d/%m/%Y %H:%M")


def dias(delta):
    texto = f"{delta.total_seconds() / 86400:+.1f}"
    return texto.replace("-", "−")


def tablas(fases, historia, horas, datos, total, participantes):
    rojos = critica(fases, datos)
    cpm_filas = ["| Fase | Depende de | Duración (h) | ES | EF | LS | LF | Holgura | Crítica |", "|---|---|---:|---:|---:|---:|---:|---:|:---:|"]
    for f in fases:
        d = datos[f["id"]]
        cpm_filas.append(f"| {f['id']} {f['nombre']} | {', '.join(f['depende']) or '—'} | {d['D']} | {d['ES']} | {d['EF']} | {d['LS']} | "
                         f"{d['LF']} | {d['H']} | {'sí' if f['id'] in rojos else 'no'} |")
    plan = ["| Fase | Plan | Real (primer intervalo a último commit) | Desviación del fin (días) | Commits | Entregable |",
            "|------------------|---------|---------------------|------:|-------------|--------------------|"]
    for f in fases:
        tramos = intervalos(f, historia)
        ini, fin = min(t[0] for t in tramos), max(t[1] for t in tramos)
        p = f"{dia(f['inicio']):%d/%m} a {dia(f['fin']):%d/%m}" if f["inicio"] else "No planeada"
        desviacion = dias(fin - dia(f["fin"], True)) if f["fin"] else "—"
        plan.append(f"| {f['id']} {f['nombre']} | {p} | {fmt(ini)} a {fmt(fin)} | {desviacion} | "
                    f"{', '.join('`' + c + '`' for c in f['commits'])} | {f['entregable']} |")
    actividades = ["| Fase | Rol A | Rol B |", "|------|------------------------------------------|------------------------------------------|"]
    actividades += [f"| {f['id']} | {f['A']} | {f['B']} |" for f in fases]
    matriz = ["| Fase | " + " | ".join(participantes) + " |", "|---|" + ":---:|" * len(participantes)]
    matriz += [f"| {f['id']} {f['nombre']} | " + " | ".join(f["raci"]) + " |" for f in fases]
    filas = ["| Fase | Horas rol A | Horas rol B | Total |", "|---|---:|---:|---:|"]
    for h in horas:
        filas.append(f"| {h['fase']} | {h['A']} | {h['B']} | {h['A'] + h['B']} |")
    ta, tb = sum(h["A"] for h in horas), sum(h["B"] for h in horas)
    filas.append(f"| **Total** | **{ta}** | **{tb}** | **{ta + tb}** |")
    return ("\n".join(cpm_filas) + f"\n\n: Método de la ruta crítica con las horas estimadas como duración (ruta crítica: {' → '.join(rojos)}, "
            f"{total} h). {{#tbl:cpm}}\n\n"
            + "\n".join(plan) + "\n\n: Plan contra ejecución real por fase; la desviación es el fin real menos el fin planeado (git log). {#tbl:plan-real}\n\n"
            + "\n".join(actividades) + "\n\n: Actividades de los roles A y B por fase (ambos los asumió el mismo alumno). {#tbl:actividades}\n\n"
            + "\n".join(matriz) + "\n\n: Matriz RACI por fase (supuesto de planeación; R realiza, A rinde cuentas, C se consulta, I se informa). {#tbl:raci}\n\n"
            + "\n".join(filas) + "\n\n: Horas estimadas por fase y rol (supuesto de planeación, docs/reporte/supuestos/costo_beneficio.json). {#tbl:horas}\n")


def main():
    with open(os.path.join(R, "supuestos", "cronograma.json"), encoding="utf-8") as archivo:
        cronograma = json.load(archivo)
    fases = cronograma["fases"]
    with open(os.path.join(R, "supuestos", "costo_beneficio.json"), encoding="utf-8") as archivo:
        horas = json.load(archivo)["desarrollo"]["horas_por_fase"]["fases"]
    historia = commits()
    datos, total = cpm(fases, horas)
    pert(fases, datos)
    gantt(fases, historia, datos, os.path.join(e.IMAGENES, "gantt.png"))
    raci(fases, cronograma["participantes_raci"])
    with open(os.path.join(R, "generado", "cronograma.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/reporte/gantt.py (plan: supuestos/cronograma.json; real: git log). No editar a mano. -->\n\n"
                      + tablas(fases, historia, horas, datos, total, cronograma["participantes_raci"]))
    # solo los commits de las fases: los posteriores (trabajo en curso) no son parte del plan
    de_fases = sorted({c for f in fases for c in f["commits"]}, key=lambda c: next(i for i, h in enumerate(historia) if h[0] == c))
    primero = next(h for h in historia if h[0] == de_fases[0])[1]
    ultimo = max(t[1] for f in fases for t in intervalos(f, historia))
    calendario = ultimo - historia[0][1]
    print(f"  commits: {len(de_fases)}, del {fmt(primero)} al {fmt(ultimo)} ({calendario.total_seconds() / 3600:.1f} h de calendario)")
    print(f"  ruta critica: {' -> '.join(critica(fases, datos))} ({total} h estimadas)")
    for f in fases:
        tramos = intervalos(f, historia)
        trabajo = sum((t[1] - t[0] for t in tramos), timedelta())
        d = datos[f["id"]]
        fin = max(t[1] for t in tramos)
        desviacion = f", desviacion del fin {dias(fin - dia(f['fin'], True))} dias" if f["fin"] else ""
        print(f"  {f['id']}: ES {d['ES']} EF {d['EF']} LS {d['LS']} LF {d['LF']} holgura {d['H']}; real {fmt(min(t[0] for t in tramos))} a {fmt(fin)}, "
              f"{trabajo.total_seconds() / 3600:.2f} h entre commits; plan {f['inicio']} a {f['fin']}{desviacion}")


if __name__ == "__main__":
    main()
