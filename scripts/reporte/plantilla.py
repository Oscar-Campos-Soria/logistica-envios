#!/usr/bin/env python3
"""Genera docs/reporte/plantilla/referencia.docx (estilos del reporte) a partir del reference.docx de pandoc.

Solo biblioteca estandar (zipfile + re): no usa python-docx. Cambia:
  - fuente Liberation Sans 12 pt, interlineado 1.5, texto justificado, idioma es-MX;
  - titulos en negritas de 16/14/12 pt (el nivel 1 empieza en pagina nueva);
  - pies de figura y de tabla centrados, en cursiva, 10 pt;
  - tablas con bordes y fila de encabezado en negritas;
  - hoja carta con margenes de 2.5 cm y numero de pagina centrado al pie (la primera pagina, la portada, sin numero).

Uso: python3 scripts/reporte/plantilla.py <salida.docx>
"""

import re
import subprocess
import sys
import zipfile

W = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"'
R = 'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"'
FUENTE = '<w:rFonts w:ascii="Liberation Sans" w:hAnsi="Liberation Sans" w:eastAsia="Liberation Sans" w:cs="Liberation Sans"/>'
MONO = '<w:rFonts w:ascii="Liberation Mono" w:hAnsi="Liberation Mono" w:eastAsia="Liberation Mono" w:cs="Liberation Mono"/>'
MARGEN = 1418  # 2.5 cm en veinteavos de punto (1 cm = 567)


def parrafo(id_, nombre, ppr, rpr="", base="Normal", siguiente="BodyText", tipo="paragraph"):
    basado = f'<w:basedOn w:val="{base}"/>' if base else ""
    sig = f'<w:next w:val="{siguiente}"/>' if siguiente and tipo == "paragraph" else ""
    return (f'<w:style w:type="{tipo}" w:customStyle="1" w:styleId="{id_}"><w:name w:val="{nombre}"/>{basado}{sig}'
            f'<w:qFormat/>{f"<w:pPr>{ppr}</w:pPr>" if ppr else ""}{f"<w:rPr>{rpr}</w:rPr>" if rpr else ""}</w:style>')


def titulo(nivel, puntos, extra=""):
    medio = puntos * 2
    salto = "<w:pageBreakBefore/>" if nivel == 1 else ""
    return parrafo(
        f"Heading{nivel}", f"heading {nivel}",
        f'<w:keepNext/><w:keepLines/>{salto}<w:spacing w:before="360" w:after="120" w:line="276" w:lineRule="auto"/>'
        f'<w:jc w:val="left"/><w:outlineLvl w:val="{nivel - 1}"/>',
        f'{FUENTE}<w:b/><w:bCs/>{extra}<w:color w:val="000000"/><w:sz w:val="{medio}"/><w:szCs w:val="{medio}"/>')


ESTILOS = {
    "Normal": parrafo("Normal", "Normal", "", "", base="", siguiente=""),
    "BodyText": parrafo("BodyText", "Body Text", '<w:spacing w:before="80" w:after="160"/><w:jc w:val="both"/>'),
    "FirstParagraph": parrafo("FirstParagraph", "First Paragraph", "", base="BodyText"),
    "Compact": parrafo("Compact", "Compact", '<w:spacing w:before="20" w:after="40" w:line="264" w:lineRule="auto"/><w:jc w:val="left"/>',
                       '<w:sz w:val="21"/><w:szCs w:val="21"/>', base="BodyText"),
    # Portada: Title = logo, institucion y carrera; Subtitle = titulo del proyecto; Author = materia, alumno y profesor;
    # Date = lugar y fecha de entrega.
    "Title": parrafo("Title", "Title", '<w:keepNext/><w:spacing w:before="0" w:after="240" w:line="300" w:lineRule="auto"/><w:jc w:val="center"/>',
                     f'{FUENTE}<w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="28"/><w:szCs w:val="28"/>', siguiente="Subtitle"),
    "Subtitle": parrafo("Subtitle", "Subtitle", '<w:keepNext/><w:spacing w:before="960" w:after="960" w:line="300" w:lineRule="auto"/><w:jc w:val="center"/>',
                        f'{FUENTE}<w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="36"/><w:szCs w:val="36"/>', siguiente="Author"),
    "Author": parrafo("Author", "Author", '<w:keepNext/><w:spacing w:before="0" w:after="120"/><w:jc w:val="center"/>', "", siguiente="Author"),
    "Date": parrafo("Date", "Date", '<w:keepNext/><w:spacing w:before="960" w:after="0"/><w:jc w:val="center"/>', ""),
    "Heading1": titulo(1, 16),
    "Heading2": titulo(2, 14),
    "Heading3": titulo(3, 12),
    "Heading4": titulo(4, 12, "<w:i/><w:iCs/>"),
    "ImageCaption": parrafo("ImageCaption", "Image Caption", '<w:spacing w:before="60" w:after="240" w:line="240" w:lineRule="auto"/><w:jc w:val="center"/>',
                            '<w:i/><w:iCs/><w:sz w:val="20"/><w:szCs w:val="20"/>', base="Caption"),
    "TableCaption": parrafo("TableCaption", "Table Caption", '<w:keepNext/><w:spacing w:before="240" w:after="60" w:line="240" w:lineRule="auto"/><w:jc w:val="center"/>',
                            '<w:i/><w:iCs/><w:sz w:val="20"/><w:szCs w:val="20"/>', base="Caption"),
    "Caption": parrafo("Caption", "Caption", '<w:jc w:val="center"/>', '<w:i/><w:iCs/><w:sz w:val="20"/><w:szCs w:val="20"/>', base="BodyText"),
    "Figure": parrafo("Figure", "Figure", '<w:keepNext/><w:spacing w:before="120" w:after="0"/><w:jc w:val="center"/>', ""),
    "CaptionedFigure": parrafo("CaptionedFigure", "Captioned Figure", '<w:keepNext/><w:spacing w:before="120" w:after="0"/><w:jc w:val="center"/>', "", base="Figure"),
    "TOCHeading": parrafo("TOCHeading", "TOC Heading", '<w:keepNext/><w:pageBreakBefore/><w:spacing w:before="0" w:after="240"/><w:jc w:val="left"/>',
                          f'{FUENTE}<w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="32"/><w:szCs w:val="32"/>', base="Normal"),
    "SourceCode": parrafo("SourceCode", "Source Code", '<w:wordWrap w:val="off"/><w:spacing w:before="0" w:after="0" w:line="240" w:lineRule="auto"/><w:jc w:val="left"/>'
                          '<w:shd w:val="clear" w:color="auto" w:fill="F2F2F2"/>', f'{MONO}<w:sz w:val="17"/><w:szCs w:val="17"/>', base="Normal", siguiente="BodyText"),
    "VerbatimChar": parrafo("VerbatimChar", "Verbatim Char", "", f'{MONO}<w:sz w:val="20"/><w:szCs w:val="20"/>', base="", tipo="character"),
    # APA 7: etiqueta en negritas y titulo en cursiva ARRIBA del objeto (un solo parrafo: alimenta el indice de figuras o
    # de tablas), y la nota DEBAJO, en 10 pt.
    "TituloObjeto": parrafo("TituloObjeto", "Titulo de objeto", '<w:keepNext/><w:keepLines/><w:spacing w:before="240" w:after="80" w:line="260" w:lineRule="auto"/><w:jc w:val="left"/>',
                            "", base="Normal", siguiente="BodyText"),
    "TituloFigura": parrafo("TituloFigura", "Titulo de figura", '<w:keepNext/><w:keepLines/><w:spacing w:before="240" w:after="80" w:line="260" w:lineRule="auto"/><w:jc w:val="left"/>',
                            "", base="TituloObjeto", siguiente="BodyText"),
    "TituloTabla": parrafo("TituloTabla", "Titulo de tabla", '<w:keepNext/><w:keepLines/><w:spacing w:before="240" w:after="80" w:line="260" w:lineRule="auto"/><w:jc w:val="left"/>',
                           "", base="TituloObjeto", siguiente="BodyText"),
    "NotaObjeto": parrafo("NotaObjeto", "Nota de objeto", '<w:spacing w:before="60" w:after="240" w:line="240" w:lineRule="auto"/><w:jc w:val="both"/>',
                          '<w:sz w:val="20"/><w:szCs w:val="20"/>', base="Normal", siguiente="BodyText"),
    "IndiceTitulo": parrafo("IndiceTitulo", "Titulo de indice", '<w:keepNext/><w:pageBreakBefore/><w:spacing w:before="0" w:after="240"/><w:jc w:val="left"/>',
                            f'{FUENTE}<w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="32"/><w:szCs w:val="32"/>', base="Normal"),
    "Bibliography": parrafo("Bibliography", "Bibliography", '<w:spacing w:before="0" w:after="160"/><w:ind w:left="720" w:hanging="720"/><w:jc w:val="left"/>', "", base="BodyText"),
    "BlockText": parrafo("BlockText", "Block Text", '<w:spacing w:before="120" w:after="120"/><w:ind w:left="567" w:right="567"/><w:jc w:val="both"/>', "<w:i/>", base="BodyText"),
}

TABLA = (
    '<w:style w:type="table" w:default="1" w:styleId="Table"><w:name w:val="Table"/><w:basedOn w:val="TableNormal"/>'
    '<w:tblPr><w:tblStyleRowBandSize w:val="1"/><w:tblStyleColBandSize w:val="1"/><w:jc w:val="center"/>'
    '<w:tblBorders><w:top w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:left w:val="single" w:sz="4" w:space="0" w:color="000000"/>'
    '<w:bottom w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:right w:val="single" w:sz="4" w:space="0" w:color="000000"/>'
    '<w:insideH w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:insideV w:val="single" w:sz="4" w:space="0" w:color="000000"/></w:tblBorders>'
    '<w:tblCellMar><w:top w:w="40" w:type="dxa"/><w:left w:w="80" w:type="dxa"/><w:bottom w:w="40" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tblCellMar></w:tblPr>'
    '<w:tblStylePr w:type="firstRow"><w:rPr><w:b/><w:bCs/></w:rPr><w:tcPr><w:shd w:val="clear" w:color="auto" w:fill="E7E6E6"/></w:tcPr></w:tblStylePr>'
    '</w:style>'
)

PREDETERMINADOS = (
    '<w:docDefaults><w:rPrDefault><w:rPr>' + FUENTE +
    '<w:sz w:val="24"/><w:szCs w:val="24"/><w:lang w:val="es-MX" w:eastAsia="es-MX" w:bidi="ar-SA"/></w:rPr></w:rPrDefault>'
    '<w:pPrDefault><w:pPr><w:spacing w:after="120" w:line="360" w:lineRule="auto"/><w:jc w:val="both"/></w:pPr></w:pPrDefault></w:docDefaults>'
)

PIE = (
    f'<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:ftr {W} {R}><w:p><w:pPr><w:jc w:val="center"/></w:pPr>'
    '<w:r><w:fldChar w:fldCharType="begin"/></w:r><w:r><w:instrText xml:space="preserve"> PAGE </w:instrText></w:r>'
    '<w:r><w:fldChar w:fldCharType="separate"/></w:r><w:r><w:t>1</w:t></w:r><w:r><w:fldChar w:fldCharType="end"/></w:r></w:p></w:ftr>'
)

SECCION = (
    '<w:sectPr><w:footerReference w:type="default" r:id="rIdPieReporte"/><w:footnotePr><w:numRestart w:val="eachSect"/></w:footnotePr>'
    f'<w:pgSz w:w="12240" w:h="15840"/><w:pgMar w:top="{MARGEN}" w:right="{MARGEN}" w:bottom="{MARGEN}" w:left="{MARGEN}" '
    'w:header="709" w:footer="709" w:gutter="0"/><w:titlePg/></w:sectPr>'
)


def reemplazar_estilo(estilos, id_, nuevo):
    patron = re.compile(r'<w:style\b[^>]*w:styleId="' + re.escape(id_) + r'"[^>]*>.*?</w:style>', re.S)
    if patron.search(estilos):
        return patron.sub(lambda _: nuevo, estilos, count=1)
    return estilos.replace("</w:styles>", nuevo + "</w:styles>")


def main():
    if len(sys.argv) != 2:
        sys.exit("Uso: plantilla.py <salida.docx>")
    base = subprocess.run(["pandoc", "--print-default-data-file", "reference.docx"], check=True, capture_output=True).stdout
    origen = sys.argv[1] + ".base"
    with open(origen, "wb") as f:
        f.write(base)
    with zipfile.ZipFile(origen) as entrada, zipfile.ZipFile(sys.argv[1], "w", zipfile.ZIP_DEFLATED) as salida:
        for info in entrada.infolist():
            datos = entrada.read(info.filename)
            if info.filename == "word/styles.xml":
                texto = re.sub(r"<w:docDefaults>.*?</w:docDefaults>", PREDETERMINADOS, datos.decode("utf-8"), flags=re.S)
                for id_, xml in ESTILOS.items():
                    texto = reemplazar_estilo(texto, id_, xml)
                texto = reemplazar_estilo(texto, "Table", TABLA)
                datos = texto.encode("utf-8")
            elif info.filename == "word/document.xml":
                texto = datos.decode("utf-8")
                if "xmlns:r=" not in texto[:2000]:
                    texto = texto.replace("<w:document ", f"<w:document {R} ", 1)
                datos = re.sub(r"<w:sectPr>.*?</w:sectPr>", SECCION, texto, flags=re.S).encode("utf-8")
            elif info.filename == "word/_rels/document.xml.rels":
                datos = datos.decode("utf-8").replace(
                    "</Relationships>",
                    '<Relationship Id="rIdPieReporte" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" '
                    'Target="footer1.xml"/></Relationships>').encode("utf-8")
            elif info.filename == "[Content_Types].xml":
                datos = datos.decode("utf-8").replace(
                    "</Types>",
                    '<Override PartName="/word/footer1.xml" '
                    'ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/></Types>').encode("utf-8")
            salida.writestr(info, datos)
        salida.writestr("word/footer1.xml", PIE)
    import os
    os.remove(origen)


if __name__ == "__main__":
    main()
