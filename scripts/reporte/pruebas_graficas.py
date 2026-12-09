#!/usr/bin/env python3
"""Figuras y tablas del bloque de pruebas (seccion 9), todas desde datos reales:

  P1 piramide_pruebas.png   pruebas por nivel, clasificadas desde docs/reporte/fuentes/resultados_pruebas.tsv
  P2 cobertura.png          cobertura de lineas y ramas por proyecto (fuentes/cobertura.txt) con la linea del 80 %
  P3 trazabilidad_rf.png    mapa RF x (casos de uso, clases, pruebas) desde datos/requerimientos.json y datos/casos_uso.json;
                            en rojo las celdas vacias (huecos de trazabilidad)
  P4 defectos.png           defectos reales por fase de deteccion y severidad (datos/defectos.json)
  generado/pruebas_niveles.md y generado/defectos.md (tablas)

Uso: python3 scripts/reporte/pruebas_graficas.py
"""

import json
import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "diagramas"))
import estilo as e  # noqa: E402

R = e.REPORTE

# Clasificacion por nivel (regla declarada en la seccion 9): primero propiedad (por nombre), luego sistema e integracion
# (por clase de prueba); el resto son unitarias.
SISTEMA = {"AplicacionTests", "MenusTests", "DemoPendientesDeCargaTests", "DemoRepartoTests", "DemoTrazasTests", "BancoRapidoTests", "HumoTests"}
INTEGRACION = {"ApiWebTests", "ApiRedFlotaTests", "ApiAbcTests", "ArchivosEstaticosTests", "IntegracionTests", "ServiciosDeAplicacionTests",
               "EstabilidadMemoriaTests", "ExportadorDiagramasTests", "PruebasEscritorioTests"}
NIVELES = ["Unitarias", "De propiedad", "De integración", "De sistema"]


def nivel(nombre):
    clase, metodo = nombre.split(".")[-2], nombre.split(".")[-1]
    if re.search(r"Propiedad|Aleatori", metodo):
        return "De propiedad"
    if clase in SISTEMA:
        return "De sistema"
    if clase in INTEGRACION:
        return "De integración"
    return "Unitarias"


def resultados():
    filas = []
    with open(os.path.join(R, "fuentes", "resultados_pruebas.tsv"), encoding="utf-8") as archivo:
        for linea in archivo:
            nombre, resultado = linea.rstrip("\n").split("\t")[:2]
            filas.append((re.sub(r"\(.*", "", nombre), resultado))
    return filas


def piramide(filas):
    """P1: piramide con el numero real de ejecuciones por nivel (de la base a la cima)."""
    plt = e.matplotlib_estilo()
    conteo = {n: 0 for n in NIVELES}
    for nombre, _ in filas:
        conteo[nivel(nombre)] += 1
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(8)))
    maximo = max(conteo.values())
    colores = [e.AZUL, e.CELESTE, e.NARANJA, e.ROJO]
    for k, n in enumerate(NIVELES):
        ancho = 0.25 + 0.75 * (len(NIVELES) - k) / len(NIVELES)  # forma de piramide (ancho decreciente)
        eje.barh(k, ancho, left=-ancho / 2, height=0.9, color=colores[k])
        eje.text(0, k, f"{n}: {conteo[n]}", ha="center", va="center", fontsize=9, fontweight="bold",
                 color="white" if k in (0, 3) else e.NEGRO)
    eje.set_xlim(-0.55, 0.55)
    eje.set_ylim(-0.6, len(NIVELES) - 0.4)
    eje.axis("off")
    figura.tight_layout()
    e.guardar_matplotlib(figura, "piramide_pruebas.png", "scripts/reporte/pruebas_graficas.py")
    return conteo, maximo


def cobertura():
    """P2: barras de cobertura de lineas y ramas por proyecto con la linea de referencia del 80 %."""
    plt = e.matplotlib_estilo()
    proyectos, lineas, ramas = [], [], []
    with open(os.path.join(R, "fuentes", "cobertura.txt"), encoding="utf-8") as archivo:
        for fila in archivo:
            m = re.match(r"\| (\*\*Total\*\*|Logistica\.\w+) \| [^|]+ \| \**([0-9.]+) %\** \| [^|]+ \| \**([0-9.]+) %\** \|", fila)
            if m:
                proyectos.append("Total" if "Total" in m.group(1) else m.group(1).replace("Logistica.", ""))
                lineas.append(float(m.group(2)))
                ramas.append(float(m.group(3)))
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(8)))
    x = range(len(proyectos))
    eje.bar([i - 0.2 for i in x], lineas, width=0.4, color=e.AZUL, label="Líneas")
    eje.bar([i + 0.2 for i in x], ramas, width=0.4, color=e.NARANJA, label="Ramas")
    for i in x:
        eje.text(i - 0.2, lineas[i] + 0.6, f"{lineas[i]:.1f}", ha="center", fontsize=8)
        eje.text(i + 0.2, ramas[i] + 0.6, f"{ramas[i]:.1f}", ha="center", fontsize=8)
    eje.axhline(80, color=e.ROJO, linestyle="--", linewidth=1)
    eje.text(len(proyectos) - 0.5, 81, "mínimo 80 %", ha="right", fontsize=8, color=e.ROJO)
    eje.set_xticks(list(x))
    eje.set_xticklabels(proyectos)
    eje.set_ylim(50, 104)
    eje.set_ylabel("Cobertura (%)")
    eje.legend(loc="lower left", ncol=2)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "cobertura.png", "scripts/reporte/pruebas_graficas.py")
    return dict(zip(proyectos, zip(lineas, ramas)))


def trazabilidad():
    """P3: por cada RF, cuantos casos de uso, clases (archivos fuente) y pruebas lo rastrean; 0 = hueco (rojo)."""
    plt = e.matplotlib_estilo()
    with open(os.path.join(R, "datos", "requerimientos.json"), encoding="utf-8") as archivo:
        rfs = json.load(archivo)["funcionales"]
    with open(os.path.join(R, "datos", "casos_uso.json"), encoding="utf-8") as archivo:
        casos = json.load(archivo)["casos"]
    filas = []
    for rf in rfs:
        uc = sorted({c["id"] for c in casos if rf["id"] in c["rf"]})
        clases = [a for a in rf["archivos"] if a.startswith("src/") and a.endswith(".cs")]
        filas.append((rf["id"], len(uc), len(clases), len(rf["pruebas"])))
    figura, eje = plt.subplots(figsize=(e.cm(9), e.cm(0.42 * len(filas) + 1.6)))
    columnas = ["Casos de uso", "Clases", "Pruebas"]
    for k, (ident, *valores) in enumerate(filas):
        y = len(filas) - 1 - k
        for j, valor in enumerate(valores):
            color = e.ROJO if valor == 0 else e.VERDE_CLARO if valor == 1 else e.VERDE
            eje.add_patch(plt.Rectangle((j, y), 1, 1, facecolor=color, edgecolor="white", linewidth=1.5))
            eje.text(j + 0.5, y + 0.5, str(valor), ha="center", va="center", fontsize=8,
                     color="white" if valor == 0 or valor > 1 else e.NEGRO, fontweight="bold" if valor == 0 else "normal")
    eje.set_xlim(0, 3)
    eje.set_ylim(0, len(filas))
    eje.set_xticks([0.5, 1.5, 2.5])
    eje.set_xticklabels(columnas)
    eje.xaxis.tick_top()
    eje.set_yticks([len(filas) - 0.5 - k for k in range(len(filas))])
    eje.set_yticklabels([f[0] for f in filas])
    eje.tick_params(length=0)
    for lado in ("top", "right", "bottom", "left"):
        eje.spines[lado].set_visible(False)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "trazabilidad_rf.png", "scripts/reporte/pruebas_graficas.py")
    return filas


def defectos():
    """P4: defectos por fase de deteccion, apilados por severidad, y su tabla."""
    plt = e.matplotlib_estilo()
    with open(os.path.join(R, "datos", "defectos.json"), encoding="utf-8") as archivo:
        lista = json.load(archivo)["defectos"]
    fases = sorted({d["fase_deteccion"] for d in lista})
    severidades = [("Alta", e.ROJO), ("Media", e.NARANJA), ("Baja", e.AMARILLO)]
    figura, eje = plt.subplots(figsize=(e.cm(12), e.cm(6.5)))
    base = [0] * len(fases)
    for severidad, color in severidades:
        valores = [sum(1 for d in lista if d["fase_deteccion"] == f and d["severidad"] == severidad) for f in fases]
        eje.bar(fases, valores, bottom=base, color=color, label=severidad, width=0.5)
        base = [b + v for b, v in zip(base, valores)]
    eje.set_ylabel("Defectos")
    eje.set_xlabel("Fase en que se detectó")
    eje.set_yticks(range(0, max(base) + 2))
    eje.legend(title="Severidad", title_fontsize=8)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "defectos.png", "scripts/reporte/pruebas_graficas.py")
    tabla = ["| ID | Defecto | Introducido | Detectado | Severidad | Prueba que lo reproduce | Corrección |", "|---|---|---|---|---|---|---|"]
    for d in lista:
        prueba = "<br>".join(f"`{p}`" for p in d["pruebas"]) or d.get("verificacion", "—")
        correccion = f"commit `{d['commit']}`" if d["commit"] else "cierre (sin commit aún)"
        tabla.append(f"| {d['id']} | **{d['titulo']}.** {d['descripcion']} | {d['fase_introduccion']} | {d['fase_deteccion']} | {d['severidad']} | "
                     f"{prueba} | {correccion} |")
    return lista, "\n".join(tabla) + "\n\n: Registro de defectos reales (fuente: docs/reporte/datos/defectos.json). {#tbl:defectos}\n"


def main():
    filas = resultados()
    conteo, _ = piramide(filas)
    cob = cobertura()
    traza = trazabilidad()
    lista, tabla_defectos = defectos()
    total = sum(conteo.values())
    niveles = ["| Nivel | Pruebas | % | Regla de clasificación |", "|---|---:|---:|---|"]
    reglas = {"Unitarias": "el resto: una clase u operación aislada", "De propiedad": "nombre con «Propiedad» o «Aleatori» (oráculo nativo o invariantes)",
              "De integración": "servicios combinados, HTTP en memoria, archivos estáticos, memoria y exportación",
              "De sistema": "aplicación de consola completa, demostración, banco rápido y humo"}
    for n in NIVELES:
        niveles.append(f"| {n} | {conteo[n]} | {100 * conteo[n] / total:.1f} | {reglas[n]} |")
    niveles.append(f"| **Total** | **{total}** | 100.0 | |")
    with open(os.path.join(R, "generado", "pruebas_niveles.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/reporte/pruebas_graficas.py desde docs/reporte/fuentes/resultados_pruebas.tsv. -->\n\n"
                      + "\n".join(niveles) + "\n\n: Pruebas por nivel en la última corrida. {#tbl:pruebas-niveles}\n")
    with open(os.path.join(R, "generado", "defectos.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/reporte/pruebas_graficas.py desde docs/reporte/datos/defectos.json. -->\n\n" + tabla_defectos)
    huecos = [(f[0], c) for f in traza for c, v in zip(("casos de uso", "clases", "pruebas"), f[1:]) if v == 0]
    print(f"  piramide: {', '.join(f'{n} {conteo[n]}' for n in NIVELES)} (total {total})")
    print(f"  cobertura total: {cob['Total'][0]} % lineas, {cob['Total'][1]} % ramas")
    print(f"  trazabilidad: {len(traza)} RF, {len(huecos)} huecos" + (f": {', '.join(f'{a} sin {b}' for a, b in huecos)}" if huecos else ""))
    print(f"  defectos: {len(lista)} ({', '.join(f'{s} {sum(1 for d in lista if d['severidad'] == s)}' for s in ('Alta', 'Media', 'Baja'))})")


if __name__ == "__main__":
    main()
