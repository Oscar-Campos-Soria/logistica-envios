#!/usr/bin/env python3
"""Tablas generadas del documento de AMSI (docs/amsi/generado/*.md):

  ers_rf.md, ers_rf_proceso.md, ers_rf_traza.md, ers_rnf.md   ERS (IEEE 830) desde docs/reporte/datos/requerimientos.json
                                                              y docs/reporte/datos/casos_uso.json
  diccionario_elementos.md   elementos de datos con tipo, longitud, dominio y ejemplo, leidos de las validaciones del
                             dominio (Validar.cs, Paquete.cs, Cliente.cs, ServicioFlota.cs, ServicioRegistroPedidos.cs)
  esquema.md                 esquema relacional en 3FN y la estructura en memoria que implementa cada tabla
  trazabilidad.png (figura)  RF -> caso de uso -> proceso del DFD -> clase -> prueba, con los huecos en rojo

Uso: python3 scripts/amsi/tablas.py
"""

import json
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(RAIZ, "scripts", "reporte", "diagramas"))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import estilo as e  # noqa: E402

e.IMAGENES = os.path.join(RAIZ, "docs", "amsi", "img", "generadas")
GENERADO = os.path.join(RAIZ, "docs", "amsi", "generado")
CABECERA = "<!-- Generado por scripts/amsi/tablas.py. No editar a mano. -->\n\n"


def leer(ruta):
    with open(os.path.join(RAIZ, ruta), encoding="utf-8") as archivo:
        return archivo.read()


def datos():
    req = json.loads(leer("docs/reporte/datos/requerimientos.json"))
    casos = json.loads(leer("docs/reporte/datos/casos_uso.json"))["casos"]
    return req, casos


def escribir(nombre, texto):
    os.makedirs(GENERADO, exist_ok=True)
    with open(os.path.join(GENERADO, nombre), "w", encoding="utf-8") as archivo:
        archivo.write(CABECERA + texto)


def codigo(lista):
    return "; ".join(f"`{x}`" for x in lista) if lista else "—"


def clases_de(rf, casos):
    """Clases que realizan un RF: los archivos de src/ que cita y las clases de los metodos de sus casos de uso."""
    clases = {os.path.splitext(os.path.basename(a))[0] for a in rf["archivos"] if a.startswith("src/") and a.endswith(".cs")}
    for c in casos:
        if rf["id"] in c["rf"]:
            clases |= {m.split(".")[0] for m in c["metodos"]}
    return sorted(clases)


def ers(req, casos):
    rf = req["funcionales"]
    t1 = ["| ID | Nombre y descripción | Prioridad | Fuente | Criterio de verificación |", "|------|---------------------------|----------|-------------|--------------------------|"]
    t2 = ["| ID | Entradas | Proceso | Salidas |", "|------|----------------|--------------------------|----------------|"]
    t3 = ["| ID | Casos de uso | Clases | Pruebas |", "|------|---------|------------------|---------------------------------|"]
    for r in rf:
        uc = [c["id"] for c in casos if r["id"] in c["rf"]]
        t1.append(f"| {r['id']} | **{r['titulo']}.** {r['descripcion']} | {r['prioridad']} | {r['fuente']} | {r['criterio']} |")
        t2.append(f"| {r['id']} | {r['entradas']} | {r['proceso']} | {r['salidas']} |")
        t3.append(f"| {r['id']} | {', '.join(uc) or '—'} | {codigo(clases_de(r, casos))} | {codigo(r['pruebas'])} |")
    escribir("ers_rf.md", "\n".join(t1) + "\n\n: Requisitos funcionales: identificación, prioridad MoSCoW, fuente y criterio de verificación (fuente: docs/reporte/datos/requerimientos.json). {#tbl:ers-rf}\n")
    escribir("ers_rf_proceso.md", "\n".join(t2) + "\n\n: Requisitos funcionales: entradas, proceso y salidas. {#tbl:ers-rf-proceso}\n")
    escribir("ers_rf_traza.md", "\n".join(t3) + "\n\n: Requisitos funcionales: trazabilidad a casos de uso, clases y pruebas. {#tbl:ers-rf-traza}\n")
    t4 = ["| ID | Categoría (ISO/IEC 25010) | Requisito y meta | Valor medido | Verificación |", "|-------|-------------|----------------------|---------------|--------------------|"]
    for r in req["no_funcionales"]:
        t4.append(f"| {r['id']} | {r['categoria']} | **{r['titulo']}.** {r['meta']} | {r['medido']} <!-- fuente: {r['fuente']} --> | {codigo(r['archivos'] + r['pruebas'])} |")
    escribir("ers_rnf.md", "\n".join(t4) + "\n\n: Requisitos no funcionales con meta medible y su verificación. {#tbl:ers-rnf}\n")
    return len(rf), len(req["no_funcionales"])


def diccionario():
    """Elementos de datos con su dominio real; cada valor se extrae del codigo para que el diccionario no se desfase."""
    validar = leer("src/Logistica.Dominio/Entidades/Validar.cs")
    paquete = leer("src/Logistica.Dominio/Entidades/Paquete.cs")
    cliente = leer("src/Logistica.Dominio/Entidades/Cliente.cs")
    flota = leer("src/Logistica.Servicios/Flota/ServicioFlota.cs")
    registro = leer("src/Logistica.Servicios/Despacho/ServicioRegistroPedidos.cs")
    prefijo = re.search(r'const string Prefijo = "([^"]+)"', validar).group(1)
    digitos = re.findall(r"valor\.Length - Prefijo\.Length (?:>=|<=) (\d+)", validar)
    peso_max = re.search(r"PesoMaximoKg = (\d+)", paquete).group(1)
    peso_min = re.search(r"PesoMinimoManualKg = ([\d.]+)", registro).group(1)
    nombre_max = re.search(r"LongitudMaximaNombre = (\d+)", cliente).group(1)
    placa = re.search(r'FormatoPlaca = new\("([^"]+)"', flota).group(1)
    filas = [
        ("numero_guia", "cadena", f"{len(prefijo) + int(digitos[0])} a {len(prefijo) + int(digitos[1])}",
         f"«{prefijo}» seguido de {digitos[0]} a {digitos[1]} dígitos (0 a 9)", f"{prefijo}000123", "Validar.NumeroGuia"),
        ("peso_kg", "decimal", "—", f"mayor que 0 y hasta {peso_max} kg; en el alta manual, de {peso_min} a {peso_max} kg", "12.5",
         "Validar.Positivo, ServicioRegistroPedidos.Validado"),
        ("codigo_postal", "cadena", "5", "exactamente 5 dígitos (0 a 9)", "25733", "Validar.CodigoPostal"),
        ("prioridad", "enumeración", "—", "Express | Estandar", "Express", "Prioridad"),
        ("folio", "entero largo", "—", "consecutivo desde 1, asignado por el generador", "42", "GeneradorDatos"),
        ("id_cliente", "entero", "—", "consecutivo desde 1", "7", "ServicioClientes.Agregar"),
        ("nombre_cliente", "cadena", f"1 a {nombre_max}", "obligatorio, sin espacios al inicio ni al final", "Ferretería Monclova",
         "Validar.Texto"),
        ("codigo_nodo", "cadena", "6", "tipo y número: ALM-nn, ACO-nn o DOM-nn", "DOM-07", "RedEjemplo (red de ejemplo)"),
        ("tipo_nodo", "enumeración", "—", "AlmacenCentral | CentroAcopio | Domicilio", "Domicilio", "TipoNodo"),
        ("placa", "cadena", "5 a 9", f"expresión regular {placa.replace('|', '¦')} (2 a 4 letras, guion, 2 a 4 dígitos)", "VAN-150",
         "ServicioFlota.Agregar"),
        ("capacidad_kg", "decimal", "—", "mayor que 0", "300", "Validar.Positivo"),
        ("estado_pedido", "enumeración", "—", "Registrado | EnColaDespacho | Despachado | AsignadoAVehiculo | EnRuta | Entregado | Cancelado",
         "EnColaDespacho", "EstadoPedido"),
        ("estado_vehiculo", "enumeración", "—", "EnBase | EnRuta", "EnBase", "EstadoVehiculo"),
        ("distancia_km", "decimal", "—", "mayor que 0", "3.4", "ConexionVial"),
        ("fecha_registro", "fecha y hora", "—", "obligatoria; la asigna el reloj del sistema", "2026-11-29 10:15", "Pedido"),
    ]
    tabla = ["| Elemento | Tipo | Longitud | Dominio (validación real) | Ejemplo | Dónde se valida |", "|-------------|-----------|---------|----------------------|-----------|--------------|"]
    tabla += [f"| {a} | {b} | {c} | {d} | `{ej}` | `{v}` |" for a, b, c, d, ej, v in filas]
    escribir("diccionario_elementos.md", "\n".join(tabla) + "\n\n: Diccionario de datos: elementos con tipo, longitud, dominio y ejemplo, tomados de las validaciones del código. {#tbl:dd-elementos}\n")
    return len(filas)


def esquema():
    import diagramas

    estructura = {
        "cliente": "TablaHash<int, Cliente> + ArregloDinamico<Cliente> (ServicioClientes)",
        "nodo": "TablaHash<string, NodoDistribucion> + vértices del GrafoPonderado (RedLogistica)",
        "conexion_vial": "aristas de la lista de adyacencia del GrafoPonderado<string>",
        "pedido": "buffer (ColaCircular o ColaEnlazada), ColaPrioridad, ListaEnlazada de pendientes de carga, TablaHash de activos y carga del Vehiculo",
        "paquete": "TablaHash<string, Paquete> + ArbolAvl<string, Paquete> por número de guía (ServicioCatalogo)",
        "vehiculo": "TablaHash<string, Vehiculo> + ArregloDinamico<Vehiculo> (ServicioFlota)",
    }
    tabla = ["| Tabla | Columnas (PK en negritas, FK marcadas) | Estructura en memoria que la implementa hoy |", "|-----------|------------------------------|------------------------|"]
    for nombre, columnas in diagramas.TABLAS:
        cols = []
        for col, tipo, pk, fk in columnas:
            texto = f"**{col}**" if pk else col
            cols.append(f"{texto} {tipo}" + (f" (FK → {fk})" if fk else ""))
        tabla.append(f"| {nombre} | {'; '.join(cols)} | {estructura[nombre]} |")
    escribir("esquema.md", "\n".join(tabla) + "\n\n: Esquema relacional en 3FN y la estructura de datos que implementa cada tabla en la versión actual. {#tbl:esquema}\n")


def trazabilidad(req, casos):
    """Figura de calor RF x (caso de uso, proceso del DFD, clase, prueba)."""
    import dfd

    plt = e.matplotlib_estilo()
    procesos = {clase: ident for ident, (_, clase) in dfd.PROCESOS.items()}
    filas = []
    for r in req["funcionales"]:
        clases = clases_de(r, casos)
        uc = [c["id"] for c in casos if r["id"] in c["rf"]]
        dfd_ids = sorted({procesos[c] for c in clases if c in procesos})
        filas.append((r["id"], len(uc), len(dfd_ids), len(clases), len(r["pruebas"])))
    figura, eje = plt.subplots(figsize=(e.cm(11), e.cm(0.42 * len(filas) + 1.6)))
    for k, (ident, *valores) in enumerate(filas):
        y = len(filas) - 1 - k
        for j, v in enumerate(valores):
            color = e.ROJO if v == 0 else e.VERDE_CLARO if v == 1 else e.VERDE
            eje.add_patch(plt.Rectangle((j, y), 1, 1, facecolor=color, edgecolor="white", linewidth=1.5))
            eje.text(j + 0.5, y + 0.5, str(v), ha="center", va="center", fontsize=8, color="white" if v != 1 else e.NEGRO,
                     fontweight="bold" if v == 0 else "normal")
    eje.set_xlim(0, 4)
    eje.set_ylim(0, len(filas))
    eje.set_xticks([0.5, 1.5, 2.5, 3.5])
    eje.set_xticklabels(["Casos\nde uso", "Procesos\ndel DFD", "Clases", "Pruebas"])
    eje.xaxis.tick_top()
    eje.set_yticks([len(filas) - 0.5 - k for k in range(len(filas))])
    eje.set_yticklabels([f[0] for f in filas])
    eje.tick_params(length=0)
    for lado in ("top", "right", "bottom", "left"):
        eje.spines[lado].set_visible(False)
    figura.tight_layout()
    e.guardar_matplotlib(figura, "trazabilidad.png", "scripts/amsi/tablas.py")
    huecos = [(f[0], n) for f in filas for n, v in zip(("caso de uso", "proceso del DFD", "clase", "prueba"), f[1:]) if v == 0]
    return filas, huecos


def trazas():
    """Extractos reales de la demostracion (docs/reporte/fuentes/demo.txt): el monticulo al procesar la recepcion y la
    traza de Dijkstra de ALM-01 a DOM-07."""
    lineas = leer("docs/reporte/fuentes/demo.txt").splitlines()

    def seccion(prefijo):
        inicio = next(k for k, l in enumerate(lineas) if l.startswith(prefijo))
        fin = next(k for k in range(inicio + 1, len(lineas)) if re.match(r"^(--- \d+\.|===)", lineas[k]))
        salida = []
        for linea in lineas[inicio:fin]:
            # las lineas largas se parten despues de "; " con sangria, para que quepan al ancho de la pagina
            while len(linea) > 82:
                separador = "; " if "; " in linea[:82] else ", " if ", " in linea[:82] else " "
                corte = linea[:82].rindex(separador) + 1
                salida.append(linea[:corte].rstrip())
                linea = " " * 8 + linea[corte:].lstrip()
            salida.append(linea)
        return "\n".join(salida).rstrip()

    for nombre, prefijo in (("traza_monticulo.md", "--- 2."), ("traza_dijkstra.md", "--- 7.")):
        escribir(nombre, "```text\n" + seccion(prefijo) + "\n```\n")


def anexo_casos(casos, principales):
    """Especificacion resumida de los casos de uso que no se detallan en la seccion 3.5."""
    actores = {a["id"]: a["nombre"] for a in json.loads(leer("docs/reporte/datos/casos_uso.json"))["actores"]}
    filas = ["| Caso | Actores | Requisitos | Métodos que lo realizan | Endpoints |", "|------------|----------|--------|--------------------|--------------|"]
    for c in casos:
        if c["id"] not in principales:
            nombres = ", ".join(actores[a] for a in c["actores"]) or "(incluido por otro caso)"
            filas.append(f"| {c['id']} {c['nombre']} | {nombres} | {', '.join(c['rf'])} | {codigo(c['metodos'])} | {codigo(c['endpoints'])} |")
    escribir("anexo_casos.md", "\n".join(filas) + "\n\n: Especificación resumida de los casos de uso restantes (fuente: docs/reporte/datos/casos_uso.json). {#tbl:anexo-casos}\n")
    return len(filas) - 2


def main():
    trazas()
    req, casos = datos()
    nrf, nrnf = ers(req, casos)
    elementos = diccionario()
    esquema()
    filas, huecos = trazabilidad(req, casos)
    restantes = anexo_casos(casos, {"UC1", "UC2b", "UC2c", "UC3", "UC4", "UC5b"})
    print(f"  anexo: {restantes} casos de uso resumidos")
    print(f"  ERS: {nrf} RF y {nrnf} RNF; diccionario: {elementos} elementos; esquema: 6 tablas")
    print(f"  trazabilidad: {len(filas)} RF, {len(huecos)} huecos" + (": " + ", ".join(f"{a} sin {b}" for a, b in huecos) if huecos else ""))


if __name__ == "__main__":
    main()
