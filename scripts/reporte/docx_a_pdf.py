#!/usr/bin/env python3
"""Convierte un .docx a PDF con LibreOffice sin interfaz, ACTUALIZANDO antes todos los indices (el campo TOC).

`soffice --convert-to pdf` no actualiza el indice que genera pandoc: el PDF saldria con "Actualice el campo". Este
script levanta LibreOffice con un perfil temporal, abre el documento por UNO, actualiza cada indice dos veces (la
segunda corrige los numeros de pagina que se recorren al crecer el propio indice) y exporta a PDF.

Uso: python3 scripts/reporte/docx_a_pdf.py <entrada.docx> <salida.pdf>
Requiere el modulo `uno` (python3-libreoffice / libreoffice-pyuno).
"""

import json
import os
import shutil
import socket
import subprocess
import sys
import tempfile
import time

import uno
from com.sun.star.beans import PropertyValue
from com.sun.star.connection import NoConnectException


def propiedad(nombre, valor):
    p = PropertyValue()
    p.Name = nombre
    p.Value = valor
    return p


def puerto_libre():
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def conectar(puerto, proceso, limite_s=60):
    local = uno.getComponentContext()
    resolutor = local.ServiceManager.createInstanceWithContext("com.sun.star.bridge.UnoUrlResolver", local)
    inicio = time.time()
    while True:
        try:
            return resolutor.resolve(f"uno:socket,host=127.0.0.1,port={puerto};urp;StarOffice.ComponentContext")
        except NoConnectException:
            if proceso.poll() is not None or time.time() - inicio > limite_s:
                raise SystemExit("No se pudo conectar con LibreOffice (soffice).")
            time.sleep(0.5)


def insertar_indice(documento, marcador, estilo):
    """Reemplaza el parrafo marcador por un indice alimentado SOLO por el estilo de parrafo dado (indice de figuras o de
    tablas en formato APA: cada titulo de objeto es un parrafo con ese estilo). Sin el marcador no hace nada."""
    buscador = documento.createSearchDescriptor()
    buscador.SearchString = marcador
    encontrado = documento.findFirst(buscador)
    if encontrado is None:
        return
    indice = documento.createInstance("com.sun.star.text.ContentIndex")
    indice.CreateFromOutline = False
    indice.CreateFromMarks = False
    indice.CreateFromLevelParagraphStyles = True
    indice.Title = ""
    encontrado.setString("")
    documento.Text.insertTextContent(encontrado, indice, False)
    uno.invoke(indice.LevelParagraphStyles, "replaceByIndex", (0, uno.Any("[]string", (estilo,))))


def main():
    if len(sys.argv) not in (3, 4):
        sys.exit("Uso: docx_a_pdf.py <entrada.docx> <salida.pdf> [datos.json]")
    datos = {}
    if len(sys.argv) == 4:
        with open(sys.argv[3], encoding="utf-8") as archivo:
            datos = json.load(archivo)
    entrada = os.path.abspath(sys.argv[1])
    salida = os.path.abspath(sys.argv[2])
    perfil = tempfile.mkdtemp(prefix="lo-reporte-")
    puerto = puerto_libre()
    proceso = subprocess.Popen(
        ["soffice", "--headless", "--invisible", "--norestore", "--nologo", "--nodefault", "--nolockcheck",
         f"-env:UserInstallation=file://{perfil}",
         f"--accept=socket,host=127.0.0.1,port={puerto};urp;StarOffice.ComponentContext"],
        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        contexto = conectar(puerto, proceso)
        escritorio = contexto.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", contexto)
        documento = escritorio.loadComponentFromURL(uno.systemPathToFileUrl(entrada), "_blank", 0, (propiedad("Hidden", True),))
        insertar_indice(documento, "@@INDICE_FIGURAS@@", "Titulo de figura")
        insertar_indice(documento, "@@INDICE_TABLAS@@", "Titulo de tabla")
        indices = documento.getDocumentIndexes()
        for _ in range(2):
            for i in range(indices.getCount()):
                indices.getByIndex(i).update()
            documento.refresh()
        print(f"Indices actualizados: {indices.getCount()}")
        if datos:
            # Metadatos del PDF (titulo, autor, asunto y palabras clave) desde datos.json.
            propiedades = documento.getDocumentProperties()
            propiedades.Title = datos["titulo"]
            propiedades.Author = datos["alumno"]
            # asunto_pdf y palabras_clave son opcionales: el documento de AMSI pide como asunto solo la asignatura
            propiedades.Subject = datos.get("asunto_pdf",
                                            f"{datos['materia']}. {datos['alumno']}, matrícula {datos['matricula']}. {datos['institucion']}.")
            propiedades.Keywords = tuple(datos.get("palabras_clave",
                                                   ("estructuras de datos", "ingeniería de software", "logística", "Dijkstra", "C#")))
        # Sin recomprimir las imagenes: los diagramas y graficas conservan su nitidez.
        opciones_pdf = uno.Any("[]com.sun.star.beans.PropertyValue", (
            propiedad("UseLosslessCompression", True),
            propiedad("ReduceImageResolution", False),
            propiedad("ExportBookmarks", True),
        ))
        documento.storeToURL(uno.systemPathToFileUrl(salida), (propiedad("FilterName", "writer_pdf_Export"), propiedad("FilterData", opciones_pdf)))
        documento.close(True)
        try:
            escritorio.terminate()
        except Exception:  # LibreOffice cierra la conexion al terminar
            pass
    finally:
        try:
            proceso.wait(timeout=20)
        except subprocess.TimeoutExpired:
            proceso.kill()
        shutil.rmtree(perfil, ignore_errors=True)


if __name__ == "__main__":
    main()
