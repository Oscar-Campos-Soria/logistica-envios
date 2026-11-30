#!/usr/bin/env python3
"""Escribe el diagrama DOT de la arquitectura leyendo las referencias REALES de cada .csproj (src/ y tests/).

Uso: python3 scripts/reporte/arquitectura.py <salida.dot>
"""

import glob
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DESCRIPCION = {
    "Logistica.Estructuras": "TDAs genericos desde cero",
    "Logistica.Dominio": "entidades y maquina de estados",
    "Logistica.Servicios": "despacho, catalogo, ruteo,\\ncarga, reparto, auditoria",
    "Logistica.Consola": "menus, demostracion, E/S",
    "Logistica.Benchmark": "banco empirico -> CSV",
    "Logistica.Web": "API minima ASP.NET Core\\n+ HTML/CSS/JS (localhost)",
    "Logistica.Tests": "pruebas xUnit",
}


def main():
    proyectos = sorted(glob.glob(os.path.join(RAIZ, "src", "*", "*.csproj")) + glob.glob(os.path.join(RAIZ, "tests", "*", "*.csproj")))
    lineas = ["digraph \"Arquitectura\" {", "  rankdir=BT;", "  node [shape=box, style=rounded, fontname=\"Liberation Sans\"];",
              "  edge [fontname=\"Liberation Sans\"];"]
    aristas = []
    for ruta in proyectos:
        nombre = os.path.splitext(os.path.basename(ruta))[0]
        estilo = ", style=\"rounded,dashed\"" if nombre.endswith(".Tests") else ""
        lineas.append(f"  \"{nombre}\" [label=\"{nombre}\\n{DESCRIPCION.get(nombre, '')}\"{estilo}];")
        with open(ruta, encoding="utf-8") as archivo:
            for incluida in re.findall(r'<ProjectReference\s+Include="([^"]+)"', archivo.read()):
                destino = os.path.splitext(os.path.basename(incluida.replace("\\", "/")))[0]
                aristas.append((nombre, destino))
    for origen, destino in aristas:
        punteada = " [style=dashed]" if origen.endswith(".Tests") else ""
        lineas.append(f"  \"{origen}\" -> \"{destino}\"{punteada};")
    lineas.append("}")
    with open(sys.argv[1], "w", encoding="utf-8") as salida:
        salida.write("\n".join(lineas) + "\n")
    print(f"  arquitectura: {len(proyectos)} proyectos, {len(aristas)} referencias")


if __name__ == "__main__":
    main()
