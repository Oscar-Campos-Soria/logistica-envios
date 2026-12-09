#!/usr/bin/env bash
# Genera el documento de Analisis y Modelado de Sistemas de Informacion:
#   docs/amsi/salida/AMSI_Logistica_Envios_Oscar_Campos.docx y .pdf
#
# Pasos: compila (Release); exporta los diagramas por reflexion de la consola y recalcula las fuentes reutilizadas del
# reporte del integrador (costo/beneficio, riesgos, cronograma, pruebas); genera los modelos del documento (DFD
# Gane-Sarson, UML de PlantUML, ER, arboles, tablas del ERS y del diccionario de datos, trazabilidad); los renderiza a
# 300 dpi; verifica que todo nombre citado en los modelos exista en el codigo (scripts/amsi/verificar_modelos.py) y que
# lo citado por los datos exista (scripts/reporte/verificar_trazabilidad.py); arma la plantilla de estilos, une las
# secciones con titulos APA, convierte con pandoc a .docx y con LibreOffice a PDF con los indices y los metadatos.
#
# Uso: bash scripts/generar_amsi.sh
set -euo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
A="$RAIZ/docs/amsi"
R="$RAIZ/docs/reporte"
SALIDA="$A/salida/AMSI_Logistica_Envios_Oscar_Campos"
AMARILLO=$'\033[1;33m'
VERDE=$'\033[1;32m'
ROJO=$'\033[1;31m'
NORMAL=$'\033[0m'
AVISOS=0

aviso() { printf '%sAVISO: %s%s\n' "$AMARILLO" "$1" "$NORMAL"; AVISOS=$((AVISOS + 1)); }
paso() { printf '%s==> %s%s\n' "$VERDE" "$1" "$NORMAL"; }
falla() { printf '%sERROR: %s%s\n' "$ROJO" "$1" "$NORMAL" >&2; exit 1; }

for herramienta in dotnet pandoc dot plantuml soffice python3 pdftotext pdfimages pdfinfo; do
    command -v "$herramienta" > /dev/null || falla "falta la herramienta '$herramienta'"
done
python3 -c "import uno" 2> /dev/null || falla "falta el modulo de Python 'uno' (paquete libreoffice-pyuno)"

cd "$RAIZ"
mkdir -p "$A/img/generadas" "$A/img/reutilizadas" "$A/diagramas" "$A/salida" "$A/generado" "$A/plantilla" "$A/revision"

paso "Compilando (Release) y exportando los diagramas por reflexion"
dotnet build Logistica.slnx -c Release -v quiet -nologo | tail -2
dotnet run -c Release --no-build --project src/Logistica.Consola -- --exportar-diagramas "$R/diagramas" > /dev/null
python3 scripts/reporte/diagramas/red_mapa.py > /dev/null
python3 scripts/reporte/diagramas/renderizar.py > /dev/null

paso "Fuentes reutilizadas del reporte del integrador (factibilidad, riesgos, cronograma y pruebas)"
python3 scripts/reporte/costo_beneficio.py > "$R/fuentes/costo_beneficio.txt"
python3 scripts/reporte/riesgos.py | tail -1
python3 scripts/reporte/gantt.py | sed -n 2p
python3 scripts/reporte/diagramas/renderizar.py pert > /dev/null
python3 scripts/reporte/diagramas/analista.py > /dev/null
python3 scripts/reporte/pruebas_graficas.py | head -2
python3 scripts/reporte/verificar_trazabilidad.py | tail -1 || falla "la trazabilidad cita archivos, pruebas, endpoints o commits que no existen"
REUTILIZADAS=(costo_beneficio tornado_vpn presupuesto_fases edt pert gantt raci matriz_riesgos matriz_riesgos_residual
              piramide_pruebas cobertura red_logistica arquitectura clases_estructuras_lineales clases_estructuras_arboles
              clases_estructuras_grafo clases_servicios_despacho clases_servicios_carga clases_web)
for nombre in "${REUTILIZADAS[@]}"; do
    cp "$R/img/generadas/$nombre.png" "$R/img/generadas/$nombre.png.json" "$A/img/reutilizadas/"
done
for tabla in costo_beneficio cronograma riesgos cobertura; do
    cp "$R/generado/$tabla.md" "$A/generado/$tabla.md"
done
echo "  ${#REUTILIZADAS[@]} figuras y 4 tablas reutilizadas"

paso "Modelos del documento"
python3 scripts/amsi/uml.py
python3 scripts/amsi/dfd.py
python3 scripts/amsi/diagramas.py
python3 scripts/amsi/tablas.py
python3 scripts/amsi/renderizar.py
python3 scripts/amsi/anchos_tablas.py
python3 scripts/amsi/verificar_modelos.py \
    || falla "un modelo nombra clases, metodos, endpoints, estados o flujos que no existen o no estan balanceados"

LOGO="img/logo-tecnm.png"
if [[ ! -f "$A/$LOGO" ]]; then
    if [[ -f "$R/img/logo-tecnm.png" ]]; then
        cp "$R/img/logo-tecnm.png" "$A/$LOGO"
    else
        aviso "falta docs/amsi/img/logo-tecnm.png: la portada lleva un recuadro con el texto 'Logo'"
        printf 'digraph{node[shape=box,width=1.6,height=1.6,fixedsize=true,label="Logo",fontname="Liberation Sans",fontsize=18,color=gray50,fontcolor=gray50];l}' \
            | dot -Tpng -Gdpi=200 -o "$A/img/generadas/logo-pendiente.png"
        LOGO="img/generadas/logo-pendiente.png"
    fi
fi
CAPTURAS=("$A"/img/capturas/*.png)
if [[ ! -e "${CAPTURAS[0]}" ]]; then
    aviso "no hay capturas de la web en docs/amsi/img/capturas/*.png: la seccion 3.6 lleva recuadros 'Captura pendiente'"
    printf 'digraph{node[shape=box,width=5,height=2.6,fixedsize=true,label="[Captura pendiente]",fontname="Liberation Sans",fontsize=22,color=gray50,fontcolor=gray40,style=dashed];c}' \
        | dot -Tpng -Gdpi=150 -o "$A/img/generadas/captura-pendiente.png"
fi
if grep -q "POR CONFIRMAR" "$A/datos.json"; then
    aviso "datos.json contiene 'POR CONFIRMAR': $(grep -o '"[a-z_]*": "POR CONFIRMAR"' "$A/datos.json" | tr '\n' ' ')"
fi

# Los textos que derivan los scripts del codigo (identificadores sin acentos) se acentuan como prosa.
python3 scripts/reporte/ortografia.py --aplicar "$A"/generado/*.md > /dev/null
python3 scripts/amsi/ortografia.py \
    || falla "la prosa tiene palabras que hunspell no conoce: corregirlas o, si son correctas, agregarlas a docs/amsi/ortografia_permitidas.txt"

paso "Plantilla de estilos y documento"
python3 scripts/reporte/plantilla.py "$A/plantilla/referencia.docx"
TEMPORAL="$(mktemp -d)"
trap 'rm -rf "$TEMPORAL"' EXIT
python3 scripts/reporte/preparar.py "$A" "$LOGO" "$TEMPORAL/amsi.md"
pandoc "$TEMPORAL/amsi.md" -o "$SALIDA.docx" --reference-doc="$A/plantilla/referencia.docx" \
    --toc --toc-depth=3 --number-sections --columns=40 --resource-path="$A" --highlight-style=tango
python3 scripts/reporte/ajustar_docx.py "$SALIDA.docx"
echo "  docx: $(du -h "$SALIDA.docx" | cut -f1)"

paso "PDF (LibreOffice, con los indices actualizados)"
python3 scripts/reporte/docx_a_pdf.py "$SALIDA.docx" "$SALIDA.pdf" "$A/datos.json" | sed 's#^#  #'

paso "Verificacion"
PAGINAS=$(pdfinfo "$SALIDA.pdf" | awk '/^Pages:/{print $2}')
ENTRADAS=$(pdftotext -l 10 "$SALIDA.pdf" - | grep -cE '\.{4,} *[0-9]+$' || true)
IMAGENES=$(pdfimages -list "$SALIDA.pdf" | awk 'NR > 2 && $3 == "image"' | wc -l)
echo "  paginas: $PAGINAS | entradas de los indices con numero de pagina: $ENTRADAS | imagenes embebidas: $IMAGENES"
[[ "$ENTRADAS" -gt 0 ]] || falla "los indices del PDF no tienen numeros de pagina"
printf '%sListo: %s.pdf%s' "$VERDE" "${SALIDA#"$RAIZ"/}" "$NORMAL"
[[ $AVISOS -gt 0 ]] && printf ' %s(%d aviso(s))%s' "$AMARILLO" "$AVISOS" "$NORMAL"
echo
