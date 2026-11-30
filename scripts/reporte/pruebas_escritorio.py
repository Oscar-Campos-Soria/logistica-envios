#!/usr/bin/env python3
"""Pruebas de escritorio (seccion 10): compara lo ESPERADO a mano (docs/reporte/datos/escritorio_esperado.json) contra lo
OBTENIDO por el programa (docs/reporte/diagramas/pruebas_escritorio.json, que escribe la opcion --exportar-diagramas al
ejecutar el codigo real) y escribe las tres tablas en docs/reporte/generado/pruebas_escritorio.md.

Si algun paso difiere, muestra las diferencias y termina con codigo 1: el generador del reporte se detiene.
Uso: python3 scripts/reporte/pruebas_escritorio.py
"""

import json
import os
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
R = os.path.join(RAIZ, "docs", "reporte")
CABECERA = ("<!-- Generado por scripts/reporte/pruebas_escritorio.py: esperado = docs/reporte/datos/escritorio_esperado.json; "
            "obtenido = docs/reporte/diagramas/pruebas_escritorio.json (codigo real). No editar a mano. -->\n\n")


def leer(ruta):
    with open(os.path.join(R, ruta), encoding="utf-8") as archivo:
        return json.load(archivo)


def comparar_monticulo(esperado, obtenido, diferencias):
    ops = obtenido["operaciones"]
    if len(esperado) != len(ops):
        diferencias.append(f"monticulo: {len(esperado)} operaciones esperadas, {len(ops)} obtenidas")
        return
    for k, (e, o) in enumerate(zip(esperado, ops)):
        pasos_o = [[p["tipo"], p["i"], p["j"], p["arreglo"]] for p in o["pasos"]]
        for campo, ve, vo in (("operacion", e["operacion"], o["operacion"]), ("folio", e["folio"], o["folio"]),
                              ("pasos", e["pasos"], pasos_o), ("final", e["final"], o["final"])):
            if ve != vo:
                diferencias.append(f"monticulo, operacion {k + 1} ({e['operacion']} {e['folio']}), {campo}: esperado {ve}, obtenido {vo}")


def comparar_lista(nombre, esperado, obtenido, diferencias):
    if len(esperado) != len(obtenido):
        diferencias.append(f"{nombre}: {len(esperado)} pasos esperados, {len(obtenido)} obtenidos")
        return
    for e, o in zip(esperado, obtenido):
        for campo in e:
            if e[campo] != o.get(campo):
                diferencias.append(f"{nombre}, paso {e['paso']} ({e['operacion']}), {campo}: esperado {e[campo]}, obtenido {o.get(campo)}")


def folios(arreglo, express):
    return "[" + ", ".join(f"**{f}**" if f in express else str(f) for f in arreglo) + "]"


def significado(operacion, k, tipo, i, j):
    if operacion == "Encolar":
        return f"hijo {i} contra su padre ⌊({i}−1)/2⌋ = {j}" if tipo == "Comparar" else f"sube: {i} ↔ {j}"
    if k == 0:
        return f"raíz ↔ último ({j}); se retira la raíz"
    if tipo == "Intercambiar":
        return f"baja: {i} ↔ {j}"
    return f"hijo derecho {i} contra hijo izquierdo {j}" if i == j + 1 and i % 2 == 0 else f"nodo {i} contra su hijo menor {j}"


def tabla_monticulo(esperado, obtenido):
    pedidos = obtenido["pedidos"]
    express = {p["folio"] for p in pedidos if p["prioridad"] == "Express"}
    cab = ["| Folio | Prioridad | Hora de registro |", "|------:|----------|------:|"]
    cab += [f"| {p['folio']} | {'Express' if p['folio'] in express else 'Estándar'} | {p['hora']} |" for p in pedidos]
    filas = ["| Paso | Operación | Comparación o intercambio | i | j | Esperado a mano | Obtenido por el programa | ¿Coincide? |",
             "|-------:|-------------|------------------------------|---:|---:|----------------|----------------|----------|"]
    n = 0
    for e, o in zip(esperado, obtenido["operaciones"]):
        titulo = f"Encolar {e['folio']}" if e["operacion"] == "Encolar" else f"Desencolar → {e['folio']}"
        if not e["pasos"]:
            n += 1
            filas.append(f"| {n} | {titulo} | sin pasos: queda en la raíz | — | — | {folios(e['final'], express)} | "
                         f"{folios(o['final'], express)} | {'Sí' if e['final'] == o['final'] else 'NO'} |")
        for k, (pe, po) in enumerate(zip(e["pasos"], o["pasos"])):
            n += 1
            tipo, i, j, arreglo = pe
            filas.append(f"| {n} | {titulo if k == 0 else ''} | {tipo}({i}, {j}): {significado(e['operacion'], k, tipo, i, j)} | {i} | {j} | "
                         f"{folios(arreglo, express)} | {folios(po['arreglo'], express)} | {'Sí' if pe == [po['tipo'], po['i'], po['j'], po['arreglo']] else 'NO'} |")
    return ("\n".join(cab) + "\n\n: Pedidos de la prueba de escritorio de la cola de prioridad (en negritas, los Express). {#tbl:escritorio-pedidos}\n\n"
            + "\n".join(filas) + "\n\n: Prueba de escritorio de la cola de prioridad: arreglo del montículo después de cada paso (i = posición que se "
            "mueve; j = su padre al encolar o el hijo comparado al desencolar). {#tbl:escritorio-monticulo}\n")


def lista(valores):
    return ", ".join(valores) if valores else "—"


def tabla_pila(esperado, obtenido):
    filas = ["| Paso | Operación | Cima | Deshacer (cima → fondo) | Rehacer (cima → fondo) | Esperado a mano | Obtenido por el programa | ¿Coincide? |",
             "|-------:|----------------|-------|----------------|-------------|-------------|-------------|----------|"]
    for e, o in zip(esperado, obtenido):
        res_e = e["resultado"] or "se apila"
        res_o = o["resultado"] or "se apila"
        filas.append(f"| {o['paso']} | {o['operacion']} | {o['cima'] or '—'} | {lista(o['deshacer'])} | {lista(o['rehacer'])} | "
                     f"{res_e} | {res_o} | {'Sí' if e == {k: o[k] for k in e} else 'NO'} |")
    return ("\n".join(filas) + "\n\n: Prueba de escritorio de las pilas de la auditoría (ServicioAuditoria real). El resultado de deshacer o "
            "rehacer es la operación que se mueve de pila. {#tbl:escritorio-pila}\n")


def tabla_cola(esperado, obtenido):
    filas = ["| Paso | Operación | Arreglo [0, 1, 2, 3, 4] | Frente | Final | Contar | Esperado a mano | Obtenido por el programa | ¿Coincide? |",
             "|-------:|-------------|--------------------|--------:|-------:|--------:|-------------|-------------|----------|"]
    for e, o in zip(esperado, obtenido):
        casillas = "[" + ", ".join(c if c else "·" for c in o["arreglo"]) + "]"
        filas.append(f"| {o['paso']} | {o['operacion']} | {casillas} | {o['frente']} | {o['final']} | {o['contar']} | "
                     f"{e['resultado']} | {o['resultado']} | {'Sí' if e == {k: o[k] for k in e} else 'NO'} |")
    return ("\n".join(filas) + "\n\n: Prueba de escritorio de la cola circular del buffer estático (capacidad 5); «·» es una casilla libre y "
            "final es la casilla donde se escribirá el siguiente. {#tbl:escritorio-cola}\n")


def main():
    esperado = leer("datos/escritorio_esperado.json")
    obtenido = leer("diagramas/pruebas_escritorio.json")
    diferencias = []
    comparar_monticulo(esperado["monticulo"], obtenido["monticulo"], diferencias)
    comparar_lista("pila", esperado["pila"], obtenido["pila"], diferencias)
    comparar_lista("cola", esperado["cola"], obtenido["cola"], diferencias)
    if diferencias:
        print("  LO ESPERADO A MANO Y LO OBTENIDO POR EL PROGRAMA DIFIEREN:")
        for d in diferencias:
            print("   - " + d)
        sys.exit(1)
    texto = (CABECERA + "### Cola de prioridad (montículo de despacho)\n\n" + tabla_monticulo(esperado["monticulo"], obtenido["monticulo"])
             + "\n### Pila de auditoría (deshacer y rehacer)\n\n" + tabla_pila(esperado["pila"], obtenido["pila"])
             + "\n### Cola circular del buffer estático\n\n" + tabla_cola(esperado["cola"], obtenido["cola"]))
    with open(os.path.join(R, "generado", "pruebas_escritorio.md"), "w", encoding="utf-8") as archivo:
        archivo.write(texto)
    pasos = sum(max(1, len(o["pasos"])) for o in esperado["monticulo"]) + len(esperado["pila"]) + len(esperado["cola"])
    print(f"  pruebas de escritorio: {pasos} filas; esperado a mano = obtenido por el programa en todas")


if __name__ == "__main__":
    main()
