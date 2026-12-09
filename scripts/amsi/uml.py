#!/usr/bin/env python3
"""Genera los diagramas UML de PlantUML que se derivan de datos o del codigo (los demas .puml de docs/amsi/diagramas/
se escriben a mano y los comprueba verificar_modelos.py):

  cu_general.puml, cu_almacen.puml, cu_ruteo.puml, cu_admin.puml   desde docs/reporte/datos/casos_uso.json
  estados_pedido.puml   transiciones de la matriz de TransicionesPedido.cs, con el evento y la guarda que exporta
                        la consola (docs/reporte/diagramas/estados_pedido.dot, --exportar-diagramas)

Uso: python3 scripts/amsi/uml.py
"""

import json
import os
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DIAGRAMAS = os.path.join(RAIZ, "docs", "amsi", "diagramas")
CABECERA = "@startuml\n!include estilo.iuml\n"
DERECHA = {"despachador", "transportista", "expositor"}
PRINCIPALES = {"UC1", "UC7", "UC2b", "UC2c", "UC3", "UC4", "UC5", "UC5b", "UC10", "UC11", "UC6", "UC13"}


def escribir(nombre, texto):
    with open(os.path.join(DIAGRAMAS, nombre), "w", encoding="utf-8") as archivo:
        archivo.write(texto)


def casos_de_uso():
    with open(os.path.join(RAIZ, "docs", "reporte", "datos", "casos_uso.json"), encoding="utf-8") as archivo:
        datos = json.load(archivo)
    actores = {a["id"]: a["nombre"] for a in datos["actores"]}
    casos = datos["casos"]
    # General: cada subsistema como un paquete con sus casos principales (el detalle, con include y extend, va por subsistema)
    texto = [CABECERA, "left to right direction", "skinparam packageStyle rectangle", "skinparam UsecaseFontSize 12",
             "' letra_minima_px: 12 (solo actores, casos y paquetes, todos de 12 px o mas)",
             "' generado por scripts/amsi/uml.py desde docs/reporte/datos/casos_uso.json"]
    for a, nombre in actores.items():
        texto.append(f'actor "{nombre}" as {a}')
    texto.append('rectangle "Sistema de gestión logística" {')
    for sub in datos["subsistemas"]:
        texto.append(f'  package "{sub["nombre"]}" {{')
        for c in casos:
            if c["subsistema"] == sub["id"] and c["id"] in PRINCIPALES:
                texto.append(f'    usecase "{c["nombre"]}" as {c["id"]}')
        texto.append("  }")
    texto.append("}")
    # enlaces ocultos: cada paquete se acomoda en dos columnas para que el diagrama no sea una sola tira de casos
    for sub in datos["subsistemas"]:
        propios = [c for c in casos if c["subsistema"] == sub["id"] and c["id"] in PRINCIPALES]
        izquierda = [c["id"] for c in propios if any(a not in DERECHA for a in c["actores"])]
        derecha = [c["id"] for c in propios if c["id"] not in izquierda]
        for x, y in zip(izquierda, derecha):
            texto.append(f"{x} -[hidden]-> {y}")
    for c in casos:
        if c["id"] in PRINCIPALES:
            for a in c["actores"]:
                # actores de la derecha: la asociacion se escribe caso -- actor para que dot los ponga despues del sistema
                texto.append(f"{c['id']} -- {a}" if a in DERECHA else f"{a} -- {c['id']}")
    texto.append("@enduml\n")
    escribir("cu_general.puml", "\n".join(texto))
    for sub in datos["subsistemas"]:
        propios = [c for c in casos if c["subsistema"] == sub["id"]]
        ids = {c["id"] for c in propios}
        direccion = "left to right direction" if sub["id"] != "ruteo" else "top to bottom direction"
        texto = [CABECERA, direccion, f"' generado por scripts/amsi/uml.py desde docs/reporte/datos/casos_uso.json"]
        usados = [a for a in actores if any(a in c["actores"] for c in propios)]
        for a in usados:
            texto.append(f'actor "{actores[a]}" as {a}')
        texto.append(f'rectangle "{sub["nombre"]}" {{')
        for c in propios:
            texto.append(f'  usecase "{c["id"]}\\n{c["nombre"]}" as {c["id"]}')
        texto.append("}")
        for c in propios:
            for a in c["actores"]:
                texto.append(f"{a} -- {c['id']}")
        for r in datos["relaciones"]:
            if r["desde"] in ids and r["hacia"] in ids:
                # en administracion el extend va sin rango: UC6 queda en la misma columna que los demas casos del supervisor
                # y su asociacion ya no rodea el sistema ni cruza el titulo
                flecha = "-[dashed,norank]->" if sub["id"] == "admin" else "..>"
                texto.append(f"{r['desde']} {flecha} {r['hacia']} : <<{r['tipo']}>>")
        texto.append("@enduml\n")
        escribir(f"cu_{sub['id']}.puml", "\n".join(texto))


def estados_pedido():
    with open(os.path.join(RAIZ, "docs", "reporte", "diagramas", "estados_pedido.dot"), encoding="utf-8") as archivo:
        dot = archivo.read()
    texto = [CABECERA, "' generado por scripts/amsi/uml.py: transiciones de TransicionesPedido con evento [guarda] de --exportar-diagramas",
             "hide empty description", "skinparam nodesep 15", "skinparam ranksep 15"]
    for origen, destino, etiqueta in re.findall(r'^\s*"?(\w+)"? -> "?(\w+)"? \[label="([^"]*)"\]', dot, re.M):
        a = "[*]" if origen == "inicio" else origen
        texto.append(f"{a} --> {destino} : {etiqueta}")
    for terminal in re.findall(r'^\s*"(\w+)" -> fin;', dot, re.M):
        texto.append(f"{terminal} --> [*]")
    texto.append("@enduml\n")
    escribir("estados_pedido.puml", "\n".join(texto))


def paquetes():
    """Diagrama de paquetes: cada proyecto de src/ con la lista de sus espacios de nombres (carpetas con codigo C#) y las
    dependencias «import» de sus ProjectReference."""
    texto = [CABECERA, "' generado por scripts/amsi/uml.py desde las carpetas y los .csproj de src/",
             "skinparam packageStyle folder", "left to right direction", "skinparam nodesep 20", "skinparam ranksep 30"]
    proyectos = sorted(p for p in os.listdir(os.path.join(RAIZ, "src")) if p.startswith("Logistica."))
    alias = {}
    for k, proyecto in enumerate(proyectos):
        alias[proyecto] = f"P{k}"
        base = os.path.join(RAIZ, "src", proyecto)
        carpetas = sorted(d for d in os.listdir(base) if os.path.isdir(os.path.join(base, d)) and d not in ("bin", "obj", "wwwroot", "Properties")
                          and any(a.endswith(".cs") for _, _, archivos in os.walk(os.path.join(base, d)) for a in archivos))
        lista = "\\n".join(carpetas) if carpetas else "(espacio de nombres raíz)"
        texto.append(f'package "{proyecto}" as P{k} {{')
        texto.append(f'  rectangle "{lista}" as N{k}')
        texto.append("}")
    for proyecto in proyectos:
        with open(os.path.join(RAIZ, "src", proyecto, proyecto + ".csproj"), encoding="utf-8") as archivo:
            for destino in re.findall(r'ProjectReference Include="[^"]*?([\w.]+)\.csproj"', archivo.read()):
                texto.append(f"{alias[proyecto]} ..> {alias[destino]} : <<import>>")
    texto.append("@enduml\n")
    escribir("paquetes.puml", "\n".join(texto))


def main():
    casos_de_uso()
    estados_pedido()
    paquetes()
    print("  UML generado: 4 diagramas de casos de uso, el de estados del pedido y el de paquetes")


if __name__ == "__main__":
    main()
