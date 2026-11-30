#!/usr/bin/env python3
"""Analisis de costo/beneficio del ESCENARIO HIPOTETICO de docs/reporte/supuestos/costo_beneficio.json.

Calcula el flujo mensual a 12 meses (mes 0 = inversion), el VPN con la tasa anual convertida a mensual, la relacion
beneficio/costo, el ROI, el periodo de recuperacion (simple y descontado) y la sensibilidad en 3 escenarios. Escribe:
  - docs/reporte/generado/costo_beneficio.md   (tablas que se incluyen en la seccion 04)
  - docs/reporte/img/generadas/costo_beneficio.png (flujo acumulado de los tres escenarios)
y muestra en la salida estandar todos los resultados.

Uso: python3 scripts/reporte/costo_beneficio.py
"""

import json
import os

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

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
            "vpn": sum(descontado), "bc": vp_beneficios / vp_costos, "roi": (b["total"] * meses - total_costos) / total_costos,
            "pr": recuperacion(acumulado), "prd": recuperacion(acumulado_desc), "meses": meses}


def tabla_supuestos(s):
    filas = ["| Parámetro | Valor | Nota |", "|--------------------------|----------:|------------------------------------------------|"]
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
    filas = ["| Escenario | Reducción de km | Costo de desarrollo | VPN (MXN) | B/C | ROI | Recuperación | Recuperación descontada |",
             "|-----------|---------:|---------------:|------------:|-----:|------:|------------:|------------:|"]
    for nombre, red, factor, r in resultados:
        filas.append(f"| {nombre} | {red:.0%} | ×{factor:g} ({pesos(r['costos']['desarrollo'])}) | {pesos(r['vpn'])} | {r['bc']:.2f} | "
                     f"{r['roi']:.0%} | {meses_texto(r['pr'])} | {meses_texto(r['prd'])} |")
    return "\n".join(filas) + "\n\n: Indicadores a 12 meses por escenario. {#tbl:cb-sensibilidad}\n"


def equilibrio(base):
    """Factor sobre el costo de desarrollo que hace VPN = 0 en el escenario base (el desarrollo se paga en el mes 0)."""
    return 1 + base["vpn"] / base["costos"]["desarrollo"]


def grafica(resultados, ruta):
    fig, eje = plt.subplots(figsize=(8, 4.2), dpi=150)
    colores = {"Pesimista": "#c5221f", "Base": "#1f5fd6", "Optimista": "#1e8e3e"}
    for nombre, _, _, r in resultados:
        eje.plot(range(r["meses"] + 1), r["acumulado_desc"], marker="o", markersize=3.5, color=colores.get(nombre), label=nombre)
    eje.axhline(0, color="black", linewidth=0.8)
    eje.set_xlabel("Mes")
    eje.set_ylabel("Flujo acumulado descontado (MXN)")
    eje.set_title("Escenario hipotético: flujo acumulado descontado a 12 meses")
    eje.grid(alpha=0.3)
    eje.legend()
    fig.tight_layout()
    fig.savefig(ruta)
    plt.close(fig)


def main():
    with open(os.path.join(R, "supuestos", "costo_beneficio.json"), encoding="utf-8") as archivo:
        s = json.load(archivo)
    resultados = [(e["nombre"], e["reduccion_km"], e["factor_costo_desarrollo"], evaluar(s, e["reduccion_km"], e["factor_costo_desarrollo"]))
                  for e in s["sensibilidad"]["escenarios"]]
    base = next(r for n, _, _, r in resultados if n == "Base")
    md = [f"<!-- Generado por scripts/reporte/costo_beneficio.py desde {FUENTE}. No editar a mano. -->", "",
          tabla_supuestos(s), tabla_base(base), tabla_flujo(base), tabla_escenarios(resultados),
          f"Punto de equilibrio: con la reducción de km del escenario base, el VPN llega a cero cuando el costo de desarrollo se "
          f"multiplica por {equilibrio(base):.2f} (unos {pesos(equilibrio(base) * base['costos']['desarrollo'])} MXN).", ""]
    os.makedirs(os.path.join(R, "generado"), exist_ok=True)
    with open(os.path.join(R, "generado", "costo_beneficio.md"), "w", encoding="utf-8") as archivo:
        archivo.write("\n".join(md))
    os.makedirs(os.path.join(R, "img", "generadas"), exist_ok=True)
    grafica(resultados, os.path.join(R, "img", "generadas", "costo_beneficio.png"))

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
              f"recuperacion {meses_texto(r['pr'])}, descontada {meses_texto(r['prd'])}, viable={'si' if r['vpn'] > 0 else 'no'}")
    print(f"Equilibrio: el VPN base es 0 con un costo de desarrollo x{equilibrio(base):.2f} = {pesos(equilibrio(base) * c['desarrollo'], 2)} MXN")
    print("Escrito: docs/reporte/generado/costo_beneficio.md y docs/reporte/img/generadas/costo_beneficio.png")


if __name__ == "__main__":
    main()
