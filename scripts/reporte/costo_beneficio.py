#!/usr/bin/env python3
"""Analisis de costo/beneficio del ESCENARIO HIPOTETICO de docs/reporte/supuestos/costo_beneficio.json.

Calcula el flujo mensual a 12 meses (mes 0 = inversion), el VPN con la tasa anual convertida a mensual, la relacion
beneficio/costo, el ROI, el periodo de recuperacion (simple y descontado) y la sensibilidad en 3 escenarios. Escribe:
  - docs/reporte/generado/costo_beneficio.md   (tablas que se incluyen en la seccion 04)
  - docs/reporte/img/generadas/costo_beneficio.png (G6: flujo acumulado descontado de los tres escenarios y su recuperacion)
  - docs/reporte/img/generadas/presupuesto_fases.png (G5: presupuesto de desarrollo por fase y rol, barras apiladas)
  - docs/reporte/img/generadas/tornado_vpn.png (G7: sensibilidad del VPN base a +-20 % en cada supuesto)
y muestra en la salida estandar todos los resultados.

Uso: python3 scripts/reporte/costo_beneficio.py
"""

import copy
import json
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "diagramas"))
import estilo as e  # noqa: E402

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
R = os.path.join(RAIZ, "docs", "reporte")
FUENTE = "docs/reporte/supuestos/costo_beneficio.json"


def v(nodo):
    return nodo["valor"]


def pesos(x, decimales=0):
    texto = f"{x:,.{decimales}f}"
    return texto if x >= 0 else "−" + texto[1:]


def costos(s, factor):
    horas = sum(f["A"] + f["B"] for f in s["desarrollo"]["horas_por_fase"]["fases"])
    tarifa = v(s["desarrollo"]["tarifa_practicante_por_hora"])
    desarrollo = horas * factor * tarifa
    c = s["capacitacion"]
    capacitacion = v(c["personas"]) * v(c["horas_por_persona"]) * v(c["costo_hora_operativo"])
    inversion = desarrollo + capacitacion + v(s["desarrollo"]["equipo_de_computo"]) + v(s["desarrollo"]["licencias"])
    mensual = v(s["mantenimiento_mensual_horas"]) * tarifa + v(s["desarrollo"]["hospedaje_mensual"])
    return {"horas": horas * factor, "desarrollo": desarrollo, "capacitacion": capacitacion, "inversion": inversion, "mantenimiento": mensual}


def beneficios(s, reduccion_km):
    e, b = s["empresa"], s["beneficios"]
    dias = v(e["dias_habiles_por_mes"])
    km_ahorrados = v(e["vehiculos"]) * v(b["km_por_dia_por_vehiculo"]) * reduccion_km * dias
    ruteo = km_ahorrados / v(b["rendimiento_km_por_litro"]) * v(b["precio_litro"])
    despacho = v(b["minutos_ahorrados_despacho_por_dia"]) / 60 * v(b["costo_hora_despachador"]) * dias
    fallidas_evitadas = v(e["envios_por_dia"]) * v(b["tasa_entregas_fallidas"]) * v(b["reduccion_relativa_fallidas"]) * dias
    reentregas = fallidas_evitadas * v(b["costo_por_reentrega"])
    return {"km_ahorrados": km_ahorrados, "ruteo": ruteo, "despacho": despacho, "fallidas_evitadas": fallidas_evitadas,
            "reentregas": reentregas, "total": ruteo + despacho + reentregas}


def recuperacion(acumulado):
    """Mes (fraccionario, interpolado) en que el flujo acumulado deja de ser negativo; None si no ocurre."""
    for mes in range(1, len(acumulado)):
        if acumulado[mes] >= 0:
            previo = acumulado[mes - 1]
            return mes - 1 + (-previo) / (acumulado[mes] - previo)
    return None


def evaluar(s, reduccion_km, factor):
    meses = v(s["evaluacion"]["horizonte_meses"])
    tasa = (1 + v(s["evaluacion"]["tasa_descuento_anual"])) ** (1 / 12) - 1
    c, b = costos(s, factor), beneficios(s, reduccion_km)
    neto = [-c["inversion"]] + [b["total"] - c["mantenimiento"]] * meses
    descontado = [x / (1 + tasa) ** m for m, x in enumerate(neto)]
    acumulado, acumulado_desc = [], []
    for x, y in zip(neto, descontado):
        acumulado.append((acumulado[-1] if acumulado else 0) + x)
        acumulado_desc.append((acumulado_desc[-1] if acumulado_desc else 0) + y)
    vp_beneficios = sum(b["total"] / (1 + tasa) ** m for m in range(1, meses + 1))
    vp_costos = c["inversion"] + sum(c["mantenimiento"] / (1 + tasa) ** m for m in range(1, meses + 1))
    total_costos = c["inversion"] + c["mantenimiento"] * meses
    return {"tasa_mensual": tasa, "costos": c, "beneficios": b, "neto": neto, "acumulado": acumulado, "acumulado_desc": acumulado_desc,
            "tir_mensual": tir(neto),
            "vpn": sum(descontado), "bc": vp_beneficios / vp_costos, "roi": (b["total"] * meses - total_costos) / total_costos,
            "pr": recuperacion(acumulado), "prd": recuperacion(acumulado_desc), "meses": meses}


def tir(neto):
    """Tasa interna de retorno mensual (biseccion sobre el VPN); None si el flujo no cambia de signo."""
    def vpn(tasa):
        return sum(x / (1 + tasa) ** m for m, x in enumerate(neto))

    bajo, alto = -0.99, 10.0
    if vpn(bajo) * vpn(alto) > 0:
        return None
    for _ in range(200):
        medio = (bajo + alto) / 2
        if vpn(bajo) * vpn(medio) <= 0:
            alto = medio
        else:
            bajo = medio
    return (bajo + alto) / 2


def tir_corta(r):
    return "—" if r["tir_mensual"] is None else f"{r['tir_mensual'] * 100:.1f} %"


def tir_texto(r):
    if r["tir_mensual"] is None:
        return "no existe"
    return f"{r['tir_mensual']:.1%} mensual ({(1 + r['tir_mensual']) ** 12 - 1:,.0%} anual)"


# Supuestos que se mueven +-20 % en el tornado (G7): (grupo, clave, etiqueta). La reduccion de km es la del escenario base.
TORNADO = [
    ("beneficios", "km_por_dia_por_vehiculo", "km por día por vehículo"), (None, "reduccion_km", "reducción de km por rutas mínimas"),
    ("beneficios", "precio_litro", "precio del litro"), ("beneficios", "rendimiento_km_por_litro", "rendimiento (km/L)"),
    ("empresa", "vehiculos", "vehículos de la flota"), ("empresa", "envios_por_dia", "envíos por día"),
    ("beneficios", "tasa_entregas_fallidas", "tasa de entregas fallidas"), ("beneficios", "reduccion_relativa_fallidas", "reducción de fallidas"),
    ("beneficios", "costo_por_reentrega", "costo por reentrega"), ("beneficios", "minutos_ahorrados_despacho_por_dia", "minutos ahorrados en despacho"),
    ("beneficios", "costo_hora_despachador", "costo hora del despachador"), ("desarrollo", "tarifa_practicante_por_hora", "tarifa por hora de desarrollo"),
    ("evaluacion", "tasa_descuento_anual", "tasa de descuento"),
]


def tornado(s, base):
    """VPN del escenario base con cada supuesto al 80 % y al 120 %, ordenado por amplitud."""
    filas = []
    for grupo, clave, etiqueta in TORNADO:
        vpns = []
        for factor in (0.8, 1.2):
            copia = copy.deepcopy(s)
            reduccion = base["reduccion"]
            if grupo is None:
                reduccion *= factor
            else:
                copia[grupo][clave]["valor"] *= factor
            vpns.append(evaluar(copia, reduccion, 1.0)["vpn"])
        filas.append((etiqueta, vpns[0], vpns[1]))
    return sorted(filas, key=lambda f: abs(f[2] - f[1]))


def tabla_supuestos(s):
    filas = ["| Parámetro | Valor | Justificación |", "|--------------------------|----------:|------------------------------------------------|"]
    for grupo in ("empresa", "capacitacion", "beneficios", "evaluacion"):
        for clave, nodo in s[grupo].items():
            if isinstance(nodo, dict) and "valor" in nodo and not isinstance(nodo["valor"], str):
                filas.append(f"| {clave.replace('_', ' ')} | {nodo['valor']:,} | {nodo['nota']} |")
    for clave in ("tarifa_practicante_por_hora", "equipo_de_computo", "licencias", "hospedaje_mensual"):
        nodo = s["desarrollo"][clave]
        filas.append(f"| {clave.replace('_', ' ')} | {nodo['valor']:,} | {nodo['nota']} |")
    nodo = s["mantenimiento_mensual_horas"]
    filas.append(f"| mantenimiento mensual (horas) | {nodo['valor']:,} | {nodo['nota']} |")
    return "\n".join(filas) + "\n\n: Supuestos del escenario hipotético (" + FUENTE + "). {#tbl:cb-supuestos}\n"


def tabla_base(r):
    c, b = r["costos"], r["beneficios"]
    filas = [
        "| Concepto | Monto (MXN) |", "|---|---:|",
        f"| Desarrollo ({c['horas']:.0f} h) | {pesos(c['desarrollo'])} |",
        f"| Capacitación | {pesos(c['capacitacion'])} |",
        f"| **Inversión inicial (mes 0)** | **{pesos(c['inversion'])}** |",
        f"| Mantenimiento mensual | {pesos(c['mantenimiento'])} |",
        f"| Ahorro mensual por ruteo ({b['km_ahorrados']:,.0f} km) | {pesos(b['ruteo'])} |",
        f"| Ahorro mensual en despacho | {pesos(b['despacho'])} |",
        f"| Ahorro mensual en reentregas ({b['fallidas_evitadas']:,.0f} evitadas) | {pesos(b['reentregas'])} |",
        f"| **Beneficio mensual total** | **{pesos(b['total'])}** |",
    ]
    return "\n".join(filas) + "\n\n: Costos y beneficios mensuales del escenario base. {#tbl:cb-base}\n"


def tabla_flujo(r):
    filas = ["| Mes | Flujo neto | Acumulado | Acumulado descontado |", "|---:|---:|---:|---:|"]
    for m in range(r["meses"] + 1):
        filas.append(f"| {m} | {pesos(r['neto'][m])} | {pesos(r['acumulado'][m])} | {pesos(r['acumulado_desc'][m])} |")
    return "\n".join(filas) + "\n\n: Flujo mensual del escenario base (MXN). {#tbl:cb-flujo}\n"


def meses_texto(x):
    return "no se recupera en el horizonte" if x is None else f"{x:.1f} meses"


def tabla_escenarios(resultados):
    filas = ["| Escenario | Reducción de km | Costo de desarrollo (MXN) | VPN (MXN) | TIR mensual | B/C | ROI | Recuperación descontada (meses) |",
             "|------------|-----------:|-------------:|--------:|---------:|-----:|------:|-------------:|"]
    for nombre, red, factor, r in resultados:
        recuperacion = "no se recupera" if r["prd"] is None else f"{r['prd']:.1f}"
        filas.append(f"| {nombre} | {red * 100:.0f} % | ×{factor:g} ({pesos(r['costos']['desarrollo'])}) | {pesos(r['vpn'])} | "
                     f"{tir_corta(r)} | {r['bc']:.2f} | {r['roi'] * 100:.0f} % | {recuperacion} |")
    return "\n".join(filas) + "\n\n: Indicadores a 12 meses por escenario. {#tbl:cb-sensibilidad}\n"


def equilibrio(base):
    """Factor sobre el costo de desarrollo que hace VPN = 0 en el escenario base (el desarrollo se paga en el mes 0)."""
    return 1 + base["vpn"] / base["costos"]["desarrollo"]


COLORES = {"Pesimista": e.ROJO, "Base": e.AZUL, "Optimista": e.VERDE}


def grafica(resultados, ruta):
    """G6: flujo acumulado descontado por escenario; el punto marca el mes (interpolado) en que se recupera la inversion."""
    plt = e.matplotlib_estilo()
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(8.5)))
    for nombre, _, _, r in resultados:
        meses = range(r["meses"] + 1)
        eje.plot(meses, [x / 1000 for x in r["acumulado_desc"]], marker="o", markersize=3, color=COLORES[nombre], label=nombre, linewidth=1.4)
        if r["prd"] is not None:
            eje.plot([r["prd"]], [0], marker="D", markersize=6, color=COLORES[nombre], markeredgecolor="black", zorder=5)
            desplazamiento = {"Optimista": (-48, 6), "Base": (6, -13), "Pesimista": (6, -13)}[nombre]
            eje.annotate(f"{r['prd']:.1f} meses", (r["prd"], 0), textcoords="offset points", xytext=desplazamiento,
                         fontsize=8, color=COLORES[nombre], fontweight="bold")
    eje.axhline(0, color="black", linewidth=0.8)
    eje.set_xlabel("Mes")
    eje.set_ylabel("Flujo acumulado descontado (miles de MXN)")
    eje.set_xticks(range(0, resultados[0][3]["meses"] + 1))
    eje.grid(alpha=0.3)
    eje.legend(title="Escenario", title_fontsize=8)
    figura.tight_layout()
    e.guardar_matplotlib(figura, os.path.basename(ruta), "scripts/reporte/costo_beneficio.py")


def grafica_presupuesto(s):
    """G5: presupuesto de desarrollo por fase (horas x tarifa), apilado por rol."""
    plt = e.matplotlib_estilo()
    fases = s["desarrollo"]["horas_por_fase"]["fases"]
    tarifa = v(s["desarrollo"]["tarifa_practicante_por_hora"])
    nombres = [f["fase"] for f in fases]
    a = [f["A"] * tarifa for f in fases]
    b = [f["B"] * tarifa for f in fases]
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(8.5)))
    y = list(range(len(fases)))[::-1]
    eje.barh(y, a, color=e.AZUL, label="Rol A: estructuras y algoritmos")
    eje.barh(y, b, left=a, color=e.NARANJA, label="Rol B: ingeniería de software")
    for yi, x1, x2 in zip(y, a, b):
        eje.text(x1 + x2 + 40, yi, f"{pesos(x1 + x2)}", va="center", fontsize=8)
    eje.set_yticks(y)
    eje.set_yticklabels(nombres)
    eje.set_xlabel(f"Costo de desarrollo (MXN, {tarifa} MXN por hora)")
    eje.set_xlim(0, max(x1 + x2 for x1, x2 in zip(a, b)) * 1.18)
    eje.legend(loc="upper center", bbox_to_anchor=(0.4, -0.16), ncol=2, frameon=False)
    eje.grid(axis="x", alpha=0.3)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "presupuesto_fases.png", "scripts/reporte/costo_beneficio.py")


def grafica_tornado(filas, base):
    """G7: tornado del VPN base; cada barra va del VPN con el supuesto al 80 % al VPN con el supuesto al 120 %."""
    plt = e.matplotlib_estilo()
    figura, eje = plt.subplots(figsize=(e.cm(16), e.cm(10)))
    centro = base["vpn"] / 1000
    for i, (etiqueta, bajo, alto) in enumerate(filas):
        bajo, alto = bajo / 1000, alto / 1000
        eje.barh(i, bajo - centro, left=centro, color=e.ROJO if bajo < centro else e.VERDE, height=0.6)
        eje.barh(i, alto - centro, left=centro, color=e.VERDE if alto > centro else e.ROJO, height=0.6)
    eje.axvline(centro, color="black", linewidth=0.9)
    extremos = [x / 1000 for f in filas for x in f[1:]]
    eje.set_xlim(min(extremos) - 1.5, max(extremos) + 1.5)
    eje.set_yticks(range(len(filas)))
    eje.set_yticklabels([f[0] for f in filas])
    eje.set_xlabel(f"VPN a 12 meses (miles de MXN); línea negra: escenario base ({centro:,.1f})")
    from matplotlib.patches import Patch

    eje.legend(handles=[Patch(color=e.VERDE, label="sube el VPN"), Patch(color=e.ROJO, label="baja el VPN")], loc="lower left")
    eje.grid(axis="x", alpha=0.3)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "tornado_vpn.png", "scripts/reporte/costo_beneficio.py")


def main():
    with open(os.path.join(R, "supuestos", "costo_beneficio.json"), encoding="utf-8") as archivo:
        s = json.load(archivo)
    resultados = [(e["nombre"], e["reduccion_km"], e["factor_costo_desarrollo"], evaluar(s, e["reduccion_km"], e["factor_costo_desarrollo"]))
                  for e in s["sensibilidad"]["escenarios"]]
    base = next(r for n, _, _, r in resultados if n == "Base")
    base["reduccion"] = next(red for n, red, _, _ in resultados if n == "Base")
    filas_tornado = tornado(s, base)
    md = [f"<!-- Generado por scripts/reporte/costo_beneficio.py desde {FUENTE}. No editar a mano. -->", "",
          tabla_supuestos(s), tabla_base(base), tabla_flujo(base), tabla_escenarios(resultados),
          f"Punto de equilibrio: con la reducción de km del escenario base, el VPN llega a cero cuando el costo de desarrollo se "
          f"multiplica por {equilibrio(base):.2f} (unos {pesos(equilibrio(base) * base['costos']['desarrollo'])} MXN).", ""]
    os.makedirs(os.path.join(R, "generado"), exist_ok=True)
    with open(os.path.join(R, "generado", "costo_beneficio.md"), "w", encoding="utf-8") as archivo:
        archivo.write("\n".join(md))
    os.makedirs(os.path.join(R, "img", "generadas"), exist_ok=True)
    grafica(resultados, os.path.join(R, "img", "generadas", "costo_beneficio.png"))
    grafica_presupuesto(s)
    grafica_tornado(filas_tornado, base)

    c, b = base["costos"], base["beneficios"]
    print("ESCENARIO HIPOTETICO (" + FUENTE + ")")
    print(f"Tasa de descuento mensual equivalente: {base['tasa_mensual']:.4%}")
    print(f"Base: inversion {pesos(c['inversion'], 2)} (desarrollo {c['horas']:.0f} h = {pesos(c['desarrollo'], 2)}, capacitacion {pesos(c['capacitacion'], 2)}), "
          f"mantenimiento {pesos(c['mantenimiento'], 2)}/mes")
    print(f"Base: beneficio mensual {pesos(b['total'], 2)} = ruteo {pesos(b['ruteo'], 2)} ({b['km_ahorrados']:.1f} km) + despacho {pesos(b['despacho'], 2)} "
          f"+ reentregas {pesos(b['reentregas'], 2)} ({b['fallidas_evitadas']:.1f} evitadas)")
    print("Mes | neto | acumulado | acumulado descontado")
    for m in range(base["meses"] + 1):
        print(f"{m:3d} | {pesos(base['neto'][m], 2)} | {pesos(base['acumulado'][m], 2)} | {pesos(base['acumulado_desc'][m], 2)}")
    for nombre, red, factor, r in resultados:
        print(f"{nombre}: reduccion km {red:.0%}, factor desarrollo x{factor:g}: VPN {pesos(r['vpn'], 2)}, B/C {r['bc']:.2f}, ROI {r['roi']:.1%}, "
              f"recuperacion {meses_texto(r['pr'])}, descontada {meses_texto(r['prd'])}, TIR {tir_texto(r)}, viable={'si' if r['vpn'] > 0 else 'no'}")
    print("Tornado (VPN base con cada supuesto al 80 % y al 120 %, de menor a mayor amplitud):")
    for etiqueta, bajo, alto in filas_tornado:
        print(f"  {etiqueta}: {pesos(bajo, 2)} .. {pesos(alto, 2)} (amplitud {pesos(abs(alto - bajo), 2)})")
    print(f"Equilibrio: el VPN base es 0 con un costo de desarrollo x{equilibrio(base):.2f} = {pesos(equilibrio(base) * c['desarrollo'], 2)} MXN")
    print("Escrito: docs/reporte/generado/costo_beneficio.md y docs/reporte/img/generadas/{costo_beneficio,presupuesto_fases,tornado_vpn}.png")


if __name__ == "__main__":
    main()
