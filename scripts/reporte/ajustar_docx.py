#!/usr/bin/env python3
"""Ajuste final del .docx que produce pandoc: si el documento tiene secciones horizontales, la ultima seccion (la que
define el sectPr del cuerpo) no es la de la portada, asi que se le quita <w:titlePg/> para que su primera pagina
conserve el numero al pie.

Uso: python3 scripts/reporte/ajustar_docx.py <documento.docx>
"""

import os
import re
import shutil
import sys
import tempfile
import zipfile


def main():
    ruta = sys.argv[1]
    temporal = tempfile.mktemp(suffix=".docx")
    with zipfile.ZipFile(ruta) as entrada, zipfile.ZipFile(temporal, "w", zipfile.ZIP_DEFLATED) as salida:
        for info in entrada.infolist():
            datos = entrada.read(info.filename)
            if info.filename == "word/document.xml":
                texto = datos.decode("utf-8")
                if texto.count("<w:sectPr") > 1:
                    i = texto.rfind("<w:sectPr")
                    texto = texto[:i] + re.sub(r"<w:titlePg/>", "", texto[i:], count=1)
                datos = texto.encode("utf-8")
            salida.writestr(info, datos)
    shutil.move(temporal, ruta)
    os.chmod(ruta, 0o644)


if __name__ == "__main__":
    main()
