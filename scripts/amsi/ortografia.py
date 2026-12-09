#!/usr/bin/env python3
"""Verifica la ortografia de la prosa del documento de AMSI con hunspell (es_MX).

Extrae la prosa de docs/amsi/secciones/*.md y docs/amsi/generado/*.md quitando lo que no es prosa: bloques de codigo,
spans `...`, comentarios HTML, destinos de imagenes y enlaces, atributos {...}, URL, rutas e identificadores (palabras
con punto, guion bajo o diagonal) y referencias cruzadas @fig:/@tbl:. Despues usa la verificacion de
scripts/reporte/ortografia.py contra docs/amsi/ortografia_permitidas.txt (nombres propios, titulos en ingles de las
referencias, siglas y terminos tecnicos revisados a mano). Sale con codigo 1 si queda alguna palabra desconocida.

Uso: python3 scripts/amsi/ortografia.py [--lista]   (--lista imprime las desconocidas sin aplicar la lista permitida)
"""

import glob
import os
import re
import sys
import tempfile

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(RAIZ, "scripts", "reporte"))
import ortografia  # noqa: E402

PERMITIDAS = os.path.join(RAIZ, "docs", "amsi", "ortografia_permitidas.txt")


def prosa(texto):
    texto = re.sub(r"```.*?```", "", texto, flags=re.S)
    texto = re.sub(r"<!--.*?-->", "", texto, flags=re.S)
    texto = re.sub(r"`[^`]*`", "", texto)
    texto = re.sub(r"\]\([^)]*\)", "]", texto)
    texto = re.sub(r"\{[^}]*\}", "", texto)
    texto = re.sub(r"https?://\S+", "", texto)
    texto = re.sub(r"@(fig|tbl|sec):[\w-]+", "", texto)
    texto = re.sub(r"\S*[/_.\\][A-Za-z]\S*", "", texto)
    return texto


def main():
    archivos = sorted(glob.glob(os.path.join(RAIZ, "docs", "amsi", "secciones", "*.md")))
    archivos += sorted(glob.glob(os.path.join(RAIZ, "docs", "amsi", "generado", "*.md")))
    with tempfile.TemporaryDirectory() as tmp:
        ruta = os.path.join(tmp, "prosa.txt")
        with open(ruta, "w", encoding="utf-8") as salida:
            for archivo in archivos:
                salida.write(prosa(open(archivo, encoding="utf-8").read()) + "\n")
        lista = PERMITIDAS
        if "--lista" in sys.argv:
            lista = os.path.join(tmp, "vacia.txt")
            open(lista, "w").close()
        desconocidas = ortografia.verificar(ruta, lista)
    if desconocidas:
        print(f"  ortografia: {len(desconocidas)} palabras desconocidas en la prosa: {' '.join(desconocidas)}")
        sys.exit(1)
    print(f"  ortografia: 0 palabras desconocidas en la prosa de {len(archivos)} archivos (hunspell es_MX)")


if __name__ == "__main__":
    main()
