#!/usr/bin/env python3
"""Genera las graficas y el resumen del banco de pruebas.

Lee los CSV de benchmark/resultados/ (modulo csv de la biblioteca estandar, sin pandas) y escribe:
  - benchmark/graficas/*.png (150 dpi)
  - benchmark/resultados/resumen.md (tablas markdown y R^2 de cada ajuste teorico)

Ajuste teorico: para un modelo y = c * f(n) (sin ordenada al origen), la c de minimos cuadrados es
    c = sum(y * f) / sum(f^2)
y la bondad del ajuste es R^2 = 1 - SS_res / SS_tot, con SS_res = sum((y - c f)^2) y SS_tot = sum((y - media(y))^2).

Uso: python3 scripts/graficar.py
"""

import csv
import math
import os
import sys

import matplotlib

matplotlib.use("Agg")  # sin ventana: solo archivos
import matplotlib.pyplot as plt  # noqa: E402

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RESULTADOS = os.path.join(RAIZ, "benchmark", "resultados")
GRAFICAS = os.path.join(RAIZ, "benchmark", "graficas")
DPI = 150

ALGORITMOS_ORDEN = ["QuickSort", "MergeSort", "HeapSort", "InsercionSort", "Array.Sort"]
PATRONES = ["aleatorio", "ordenado", "inverso", "urgencia"]
COLORES = {
    "QuickSort": "tab:blue", "MergeSort": "tab:green", "HeapSort": "tab:orange",
    "InsercionSort": "tab:red", "Array.Sort": "tab:gray",
}

ajustes = []  # (escenario, serie, modelo, c, r2, puntos)


# ----------------------------------------------------------------------------- utilidades

def leer(nombre):
    ruta = os.path.join(RESULTADOS, nombre)
    if not os.path.exists(ruta):
        sys.exit(f"No existe {ruta}: ejecute primero el banco de pruebas.")
    with open(ruta, newline="", encoding="utf-8") as archivo:
        return list(csv.DictReader(archivo))


def num(fila, columna):
    valor = fila.get(columna, "")
    return float(valor) if valor not in ("", None) else None


def medidas(filas):
    return [f for f in filas if f.get("estado", "medido") == "medido"]


def ajustar(xs, ys, modelo):
    """c de minimos cuadrados para y = c * modelo(x) y su R^2."""
    fs = [modelo(x) for x in xs]
    c = sum(y * f for y, f in zip(ys, fs)) / sum(f * f for f in fs)
    media = sum(ys) / len(ys)
    ss_res = sum((y - c * f) ** 2 for y, f in zip(ys, fs))
    ss_tot = sum((y - media) ** 2 for y in ys)
    r2 = 1 - ss_res / ss_tot if ss_tot > 0 else 1.0
    return c, r2


def registrar_ajuste(escenario, serie, modelo_texto, c, r2, puntos):
    ajustes.append((escenario, serie, modelo_texto, c, r2, puntos))


def nlogn(n):
    return n * math.log2(n)


def guardar(fig, nombre):
    ruta = os.path.join(GRAFICAS, nombre)
    fig.tight_layout()
    fig.savefig(ruta, dpi=DPI)
    plt.close(fig)
    print(f"  {os.path.relpath(ruta, RAIZ)}")


def ms(x):
    return f"{x:,.3f}" if x is not None else "-"


# ----------------------------------------------------------------------------- ordenamiento

def modelo_insercion(patron):
    return (lambda n: n, "c*n") if patron == "ordenado" else (lambda n: n * n, "c*n^2")


def graficas_ordenamiento(filas):
    for patron in PATRONES:
        fig, ejes = plt.subplots(1, 2, figsize=(12, 4.8))
        for eje, tipo in zip(ejes, ["Paquete", "int"]):
            for algoritmo in ALGORITMOS_ORDEN:
                serie = [f for f in medidas(filas) if f["patron"] == patron and f["tipo_dato"] == tipo and f["algoritmo"] == algoritmo]
                if not serie:
                    continue
                xs = [num(f, "n") for f in serie]
                ys = [num(f, "cpu_mediana_ms") for f in serie]
                eje.plot(xs, ys, "o-", color=COLORES[algoritmo], label=algoritmo)
                if algoritmo == "InsercionSort":
                    modelo, texto = modelo_insercion(patron)
                else:
                    modelo, texto = nlogn, "c*n*log2(n)"
                c, r2 = ajustar(xs, ys, modelo)
                registrar_ajuste("ordenamiento", f"{algoritmo} {tipo} {patron}", texto, c, r2, len(xs))
                xs_finos = [xs[0] + (xs[-1] - xs[0]) * i / 50 for i in range(51)]
                eje.plot(xs_finos, [c * modelo(x) for x in xs_finos], ":", color=COLORES[algoritmo], alpha=0.8)
            eje.set_xscale("log")
            eje.set_yscale("log")
            eje.set_title(f"{tipo}[] - patron {patron}")
            eje.set_xlabel("n (elementos)")
            eje.set_ylabel("tiempo de CPU (ms, escala log)")
            eje.grid(True, which="both", alpha=0.3)
            eje.legend(fontsize=8)
        fig.suptitle(f"Ordenamiento: tiempo de CPU contra n (patron {patron}); punteado = ajuste c*n*log2(n) (insercion: {modelo_insercion(patron)[1]})")
        guardar(fig, f"ordenamiento_tiempo_{patron}.png")

    fig, ejes = plt.subplots(2, 2, figsize=(11, 8), sharex=True)
    for eje, patron in zip(ejes.flat, PATRONES):
        for algoritmo in ["QuickSort", "MergeSort", "HeapSort", "Array.Sort"]:
            serie = [f for f in medidas(filas) if f["patron"] == patron and f["tipo_dato"] == "Paquete" and f["algoritmo"] == algoritmo]
            xs = [num(f, "n") for f in serie]
            ys = [num(f, "comparaciones") / nlogn(num(f, "n")) for f in serie]
            eje.plot(xs, ys, "o-", color=COLORES[algoritmo], label=algoritmo)
        eje.set_xscale("log")
        eje.set_title(f"patron {patron}")
        eje.set_xlabel("n (elementos)")
        eje.set_ylabel("comparaciones / (n log2 n)")
        eje.set_ylim(bottom=0)
        eje.grid(True, alpha=0.3)
        eje.legend(fontsize=8)
    fig.suptitle("Comparaciones medidas divididas entre n*log2(n) (Paquete[]): casi constante = O(n log n)")
    guardar(fig, "ordenamiento_comparaciones.png")

    n_max = max(num(f, "n") for f in filas)
    algoritmos = ["QuickSort", "MergeSort", "HeapSort", "Array.Sort"]
    fig, eje = plt.subplots(figsize=(10, 5))
    ancho = 0.8 / len(algoritmos)
    for i, algoritmo in enumerate(algoritmos):
        alturas = []
        for patron in PATRONES:
            fila = next(f for f in medidas(filas) if f["patron"] == patron and f["tipo_dato"] == "Paquete" and f["algoritmo"] == algoritmo and num(f, "n") == n_max)
            alturas.append(num(fila, "cpu_mediana_ms"))
        posiciones = [p + i * ancho for p in range(len(PATRONES))]
        barras = eje.bar(posiciones, alturas, ancho, color=COLORES[algoritmo], label=algoritmo)
        eje.bar_label(barras, fmt="%.1f", fontsize=7)
    eje.set_xticks([p + ancho * (len(algoritmos) - 1) / 2 for p in range(len(PATRONES))], PATRONES)
    eje.set_ylabel("tiempo de CPU (ms)")
    eje.set_xlabel("patron de entrada")
    eje.set_title(f"Ordenamiento de {int(n_max):,} paquetes por patron (InsercionSort omitido: O(n^2))")
    eje.grid(True, axis="y", alpha=0.3)
    eje.legend()
    guardar(fig, "ordenamiento_patrones_100k.png")


def resumen_ordenamiento(filas):
    tamanos = sorted({int(num(f, "n")) for f in filas})
    lineas = ["## Ordenamiento", "",
              "Tiempo de CPU (mediana, ms) por tamano. `comp/teo` = comparaciones medidas / teorico en el n mayor medido "
              "(teorico n log2 n; insercion: n^2/4 aleatorio, n^2/2 inverso, n - 1 ordenado, n^2/8 urgencia). "
              "Los casos omitidos muestran la estimacion extrapolada c*n^2 entre parentesis.", ""]
    for tipo in ["Paquete", "int"]:
        lineas.append(f"### {tipo}[]")
        lineas.append("")
        lineas.append("| patron | algoritmo | " + " | ".join(f"n={n:,}" for n in tamanos) + " | comp/teo |")
        lineas.append("|---|---|" + "---:|" * (len(tamanos) + 1))
        for patron in PATRONES:
            for algoritmo in ALGORITMOS_ORDEN:
                serie = {int(num(f, "n")): f for f in filas if f["patron"] == patron and f["tipo_dato"] == tipo and f["algoritmo"] == algoritmo}
                celdas = []
                for n in tamanos:
                    f = serie.get(n)
                    if f is None:
                        celdas.append("-")
                    elif f["estado"] != "medido":
                        celdas.append(f"omitido (~{num(f, 'estimacion_ms'):,.0f})")
                    else:
                        celdas.append(ms(num(f, "cpu_mediana_ms")))
                medidas_serie = [f for f in serie.values() if f["estado"] == "medido"]
                razon = num(max(medidas_serie, key=lambda f: num(f, "n")), "razon_empirica_teorica") if medidas_serie else None
                lineas.append(f"| {patron} | {algoritmo} | " + " | ".join(celdas) + f" | {razon:.3f} |")
        lineas.append("")
    return lineas


# ----------------------------------------------------------------------------- busqueda

def etiqueta_busqueda(f):
    return f["algoritmo"] if f["patron"] == "n/a" else f"{f['algoritmo']} ({f['patron']})"


def graficas_busqueda(filas):
    series = {}
    for f in medidas(filas):
        series.setdefault(etiqueta_busqueda(f), []).append(f)
    fig, eje = plt.subplots(figsize=(10, 5.5))
    for etiqueta, serie in series.items():
        eje.plot([num(f, "n") for f in serie], [num(f, "ns_por_busqueda") for f in serie], "o-", label=etiqueta)
    eje.set_xscale("log")
    eje.set_yscale("log")
    eje.set_xlabel("n (guias en el catalogo)")
    eje.set_ylabel("tiempo por busqueda (ns, escala log)")
    eje.set_title("Busqueda de guias: 10,000 existentes + 1,000 inexistentes (O(n): 1,000 + 100)")
    eje.grid(True, which="both", alpha=0.3)
    eje.legend(fontsize=8)
    guardar(fig, "busqueda_ns.png")

    fig, eje = plt.subplots(figsize=(9, 5.5))
    for algoritmo, orden, estilo in [("ArbolAvl", "consecutivas", "o-"), ("ArbolAvl", "aleatorias", "s--"),
                                     ("ArbolBinarioBusqueda", "consecutivas", "o-"), ("ArbolBinarioBusqueda", "aleatorias", "s--")]:
        serie = [f for f in medidas(filas) if f["algoritmo"] == algoritmo and f["patron"] == orden]
        if serie:
            eje.plot([num(f, "n") for f in serie], [num(f, "altura") for f in serie], estilo, label=f"{algoritmo} ({orden})")
    ns = sorted({num(f, "n") for f in filas})
    xs = [ns[0] + (ns[-1] - ns[0]) * i / 100 for i in range(101)]
    eje.plot(xs, [1.44 * math.log2(x + 2) for x in xs], "k:", label="cota AVL 1.44*log2(n+2)")
    eje.plot(xs, [math.log2(x) for x in xs], color="gray", linestyle="-.", label="log2(n)")
    eje.set_xscale("log")
    eje.set_yscale("log")
    eje.set_xlabel("n (guias)")
    eje.set_ylabel("altura del arbol (niveles, escala log)")
    eje.set_title("Altura: AVL contra ABB simple (guias consecutivas = el ABB degenera en lista)")
    eje.grid(True, which="both", alpha=0.3)
    eje.legend(fontsize=8)
    guardar(fig, "busqueda_alturas.png")


def resumen_busqueda(filas):
    tamanos = sorted({int(num(f, "n")) for f in filas})
    lineas = ["## Busqueda", "",
              "ns por busqueda (mediana). `comp/busq` = comparaciones por busqueda en el n mayor medido; teorico por busqueda: "
              "1 (tabla hash), log2 n (AVL, ABB aleatorio, binaria), n/2 (secuencial, ABB degenerado).", "",
              "| estructura | insercion | " + " | ".join(f"n={n:,}" for n in tamanos) + " | comp/busq | teorico | altura | factor de carga | cadena max |",
              "|---|---|" + "---:|" * (len(tamanos) + 5)]
    claves = []
    for f in filas:
        clave = (f["algoritmo"], f["patron"])
        if clave not in claves:
            claves.append(clave)
    for algoritmo, orden in claves:
        serie = {int(num(f, "n")): f for f in filas if f["algoritmo"] == algoritmo and f["patron"] == orden}
        celdas = []
        for n in tamanos:
            f = serie.get(n)
            celdas.append("-" if f is None else ("omitido" if f["estado"] != "medido" else f"{num(f, 'ns_por_busqueda'):,.0f}"))
        ultima = max((f for f in serie.values() if f["estado"] == "medido"), key=lambda f: num(f, "n"))
        extra = [f"{num(ultima, 'comparaciones'):,.1f}", f"{num(ultima, 'teorico'):,.1f}",
                 ultima["altura"] or "-", (f"{num(ultima, 'factor_carga'):.3f}" if ultima["factor_carga"] else "-"), ultima["cadena_maxima"] or "-"]
        lineas.append(f"| {algoritmo} | {orden} | " + " | ".join(celdas) + " | " + " | ".join(extra) + " |")
    lineas.append("")
    return lineas


# ----------------------------------------------------------------------------- cola de prioridad y Dijkstra

def graficas_cola(filas):
    fig, eje = plt.subplots(figsize=(9, 5.5))
    for algoritmo, modelo, texto, color in [("Monticulo", nlogn, "c*n*log2(n)", "tab:blue"), ("ListaOrdenada", lambda n: n * n, "c*n^2", "tab:red")]:
        serie = [f for f in medidas(filas) if f["algoritmo"] == algoritmo]
        xs = [num(f, "n") for f in serie]
        ys = [num(f, "cpu_mediana_ms") for f in serie]
        c, r2 = ajustar(xs, ys, modelo)
        registrar_ajuste("cola_prioridad", algoritmo, texto, c, r2, len(xs))
        eje.plot(xs, ys, "o-", color=color, label=f"{algoritmo} (medido)")
        xs_finos = [xs[0] + (xs[-1] - xs[0]) * i / 50 for i in range(51)]
        eje.plot(xs_finos, [c * modelo(x) for x in xs_finos], ":", color=color, label=f"ajuste {texto} (R^2={r2:.4f})")
    eje.set_xscale("log")
    eje.set_yscale("log")
    eje.set_xlabel("n (elementos encolados y desencolados)")
    eje.set_ylabel("tiempo de CPU (ms, escala log)")
    eje.set_title("Cola de prioridad: monticulo binario contra lista enlazada ordenada")
    eje.grid(True, which="both", alpha=0.3)
    eje.legend(fontsize=8)
    guardar(fig, "cola_prioridad.png")


def graficas_dijkstra(filas):
    serie = medidas(filas)
    vs = [num(f, "vertices") for f in serie]
    es = [num(f, "aristas") for f in serie]
    ys = [num(f, "cpu_mediana_ms") for f in serie]
    fs = [(v + e) * math.log2(v) for v, e in zip(vs, es)]
    c, r2 = ajustar(fs, ys, lambda f: f)
    registrar_ajuste("dijkstra", "Dijkstra+Monticulo", "c*(V+E)*log2(V)", c, r2, len(vs))
    fig, eje = plt.subplots(figsize=(9, 5.5))
    eje.plot(vs, ys, "o-", color="tab:purple", label="Dijkstra (medido)")
    eje.plot(vs, [c * f for f in fs], ":", color="tab:purple", label=f"ajuste c*(V+E)*log2(V) (R^2={r2:.4f})")
    eje.set_xscale("log")
    eje.set_yscale("log")
    eje.set_xlabel("V (vertices; E aprox. 4V aristas)")
    eje.set_ylabel("tiempo de CPU (ms, escala log)")
    eje.set_title("Dijkstra con monticulo y eliminacion perezosa en grafos aleatorios conexos")
    eje.grid(True, which="both", alpha=0.3)
    eje.legend(fontsize=8)
    guardar(fig, "dijkstra.png")


def resumen_cola(filas):
    tamanos = sorted({int(num(f, "n")) for f in filas})
    lineas = ["## Cola de prioridad", "", "Encolar n y desencolar n (CPU, mediana, ms). `comp/teo` en el n mayor medido (teorico n log2 n contra n^2/2).", "",
              "| estructura | " + " | ".join(f"n={n:,}" for n in tamanos) + " | comparaciones | comp/teo |", "|---|" + "---:|" * (len(tamanos) + 2)]
    for algoritmo in ["Monticulo", "ListaOrdenada"]:
        serie = {int(num(f, "n")): f for f in filas if f["algoritmo"] == algoritmo}
        celdas = ["-" if serie.get(n) is None else ("omitido" if serie[n]["estado"] != "medido" else ms(num(serie[n], "cpu_mediana_ms"))) for n in tamanos]
        ultima = max((f for f in serie.values() if f["estado"] == "medido"), key=lambda f: num(f, "n"))
        lineas.append(f"| {algoritmo} | " + " | ".join(celdas) + f" | {num(ultima, 'comparaciones'):,.0f} | {num(ultima, 'razon_empirica_teorica'):.3f} |")
    lineas.append("")
    return lineas


def resumen_dijkstra(filas):
    lineas = ["## Dijkstra", "", "Grafos aleatorios conexos, pesos 1-100. `ns/unidad` = mediana en ns / ((V+E) log2 V): constante si el costo es O((V+E) log V).", "",
              "| V | E | construccion (ms) | pared mediana (ms) | CPU mediana (ms) | desv (ms) | ns/unidad |", "|---:|---:|---:|---:|---:|---:|---:|"]
    for f in filas:
        lineas.append(f"| {int(num(f, 'vertices')):,} | {int(num(f, 'aristas')):,} | {ms(num(f, 'construccion_ms'))} | {ms(num(f, 'mediana_ms'))} | "
                      f"{ms(num(f, 'cpu_mediana_ms'))} | {ms(num(f, 'desv_ms'))} | {num(f, 'razon_empirica_teorica'):.2f} |")
    lineas.append("")
    return lineas


# ----------------------------------------------------------------------------- principal

def main():
    os.makedirs(GRAFICAS, exist_ok=True)
    orden = leer("ordenamiento.csv")
    busqueda = leer("busqueda.csv")
    cola = leer("cola_prioridad.csv")
    dijkstra = leer("dijkstra.csv")

    print("Graficas:")
    graficas_ordenamiento(orden)
    graficas_busqueda(busqueda)
    graficas_cola(cola)
    graficas_dijkstra(dijkstra)

    entorno = ""
    ruta_entorno = os.path.join(RESULTADOS, "entorno.txt")
    if os.path.exists(ruta_entorno):
        with open(ruta_entorno, encoding="utf-8") as archivo:
            entorno = archivo.read().strip()

    lineas = ["# Resumen del banco de pruebas", "",
              "Generado por `scripts/graficar.py` a partir de `benchmark/resultados/*.csv`. Tiempos = mediana de R repeticiones "
              "(1 calentamiento sin medir, GC completo antes de cada repeticion); las comparaciones se cuentan en la corrida de calentamiento.", "",
              "## Entorno", "", "```", entorno, "```", ""]
    lineas += resumen_ordenamiento(orden)
    lineas += resumen_busqueda(busqueda)
    lineas += resumen_cola(cola)
    lineas += resumen_dijkstra(dijkstra)
    lineas += ["## Ajustes teoricos (minimos cuadrados, y = c * f(n))", "",
               "R^2 cercano a 1 = la curva teorica explica los tiempos medidos (CPU). Con 2 o 3 puntos el R^2 es orientativo.", "",
               "| escenario | serie | modelo | c | R^2 | puntos |", "|---|---|---|---:|---:|---:|"]
    for escenario, serie, modelo, c, r2, puntos in ajustes:
        lineas.append(f"| {escenario} | {serie} | {modelo} | {c:.3e} | {r2:.4f} | {puntos} |")
    lineas.append("")

    ruta_resumen = os.path.join(RESULTADOS, "resumen.md")
    with open(ruta_resumen, "w", encoding="utf-8") as archivo:
        archivo.write("\n".join(lineas))
    print(f"Resumen: {os.path.relpath(ruta_resumen, RAIZ)}")


if __name__ == "__main__":
    main()
