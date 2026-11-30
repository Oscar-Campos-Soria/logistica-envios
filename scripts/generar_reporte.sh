#!/usr/bin/env bash
# Genera el documento tecnico: docs/reporte/salida/Reporte_Tecnico_Logistica.docx y .pdf
#
# Pasos: compila (Release), exporta los diagramas DOT desde los objetos reales (--exportar-diagramas) y la arquitectura
# desde los .csproj, los renderiza a PNG, copia las graficas del banco, genera las tablas de complejidad desde la
# documentacion XML, captura la salida de la demo, arma la plantilla de estilos, une las secciones (portada desde
# datos.json, figuras y tablas numeradas), convierte con pandoc a .docx y con LibreOffice a PDF actualizando el indice.
#
# Uso: bash scripts/generar_reporte.sh [--con-pruebas]
#   --con-pruebas  ademas vuelve a capturar en docs/reporte/fuentes/ el conteo de pruebas, la cobertura, las metricas
#                  de codigo y las salidas de las pruebas que se citan (tarda alrededor de un minuto mas).
set -euo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
R="$RAIZ/docs/reporte"
SALIDA="$R/salida/Reporte_Tecnico_Logistica"
AMARILLO=$'\033[1;33m'
VERDE=$'\033[1;32m'
ROJO=$'\033[1;31m'
NORMAL=$'\033[0m'
AVISOS=0

aviso() { printf '%sAVISO: %s%s\n' "$AMARILLO" "$1" "$NORMAL"; AVISOS=$((AVISOS + 1)); }
paso() { printf '%s==> %s%s\n' "$VERDE" "$1" "$NORMAL"; }
falla() { printf '%sERROR: %s%s\n' "$ROJO" "$1" "$NORMAL" >&2; exit 1; }

CON_PRUEBAS=0
case "${1:-}" in
    --con-pruebas) CON_PRUEBAS=1 ;;
    "") ;;
    *) falla "argumento desconocido: $1 (uso: bash scripts/generar_reporte.sh [--con-pruebas])" ;;
esac

for herramienta in dotnet pandoc dot soffice python3 pdftotext pdfimages pdfinfo; do
    command -v "$herramienta" > /dev/null || falla "falta la herramienta '$herramienta'"
done
python3 -c "import uno" 2> /dev/null || falla "falta el modulo de Python 'uno' (paquete libreoffice-pyuno)"

cd "$RAIZ"
mkdir -p "$R/img/generadas" "$R/img/benchmark" "$R/diagramas" "$R/salida" "$R/fuentes" "$R/generado" "$R/plantilla"

paso "Compilando (Release)"
dotnet build Logistica.slnx -c Release -v quiet -nologo | tail -3

paso "Diagramas desde el codigo"
dotnet run -c Release --no-build --project src/Logistica.Consola -- --exportar-diagramas "$R/diagramas" | sed 's#^#  #'
python3 scripts/reporte/arquitectura.py "$R/diagramas/arquitectura.dot"
for fuente in "$R"/diagramas/*.dot; do
    dot -Tpng -Gdpi=200 "$fuente" -o "$R/img/generadas/$(basename "${fuente%.dot}").png"
done
echo "  $(ls "$R"/diagramas/*.dot | wc -l) diagramas renderizados en docs/reporte/img/generadas/"

paso "Graficas del banco de pruebas"
cp benchmark/graficas/*.png "$R/img/benchmark/"
echo "  $(ls benchmark/graficas/*.png | wc -l) graficas copiadas"

paso "Tablas de complejidad (documentacion XML)"
python3 scripts/reporte/complejidad.py src/Logistica.Estructuras/bin/Release/net10.0/Logistica.Estructuras.xml "$R/generado/complejidad.md"

paso "Fuentes citadas"
dotnet run -c Release --no-build --project src/Logistica.Consola -- --demo --sin-pausa > "$R/fuentes/demo.txt"
echo "  demo: $(wc -l < "$R/fuentes/demo.txt") lineas"
if [[ $CON_PRUEBAS -eq 1 ]]; then
    dotnet test Logistica.slnx 2>&1 | tail -1 > "$R/fuentes/pruebas.txt"
    rm -rf tests/Logistica.Tests/TestResults
    dotnet test Logistica.slnx --collect:"XPlat Code Coverage" > /dev/null
    python3 scripts/cobertura.py > "$R/fuentes/cobertura.txt"
    python3 scripts/metricas_codigo.py --sin-detalle > "$R/fuentes/metricas.txt"
    filtro="FullyQualifiedName~DijkstraTests|FullyQualifiedName~QuickSortTests|FullyQualifiedName~EficienciaOrdenamientoTests|FullyQualifiedName~EstabilidadMemoriaTests"
    for configuracion in Debug Release; do
        dotnet test Logistica.slnx -c "$configuracion" --filter "$filtro" --logger "console;verbosity=detailed" 2>&1 \
            | sed -n '/^  Correctas\|^  Con error/{s/ \[.*//;h};/Mensajes de salida/,/^  Correctas\|^  Con error/{/Mensajes de salida/{x;p;x};/^\s*$/d;/^  Correctas\|^  Con error/d;p}' \
            > "$R/fuentes/salidas_pruebas_${configuracion,,}.txt"
    done
    echo "  $(cat "$R/fuentes/pruebas.txt")"
fi

LOGO="img/logo-tecnm.png"
if [[ ! -f "$R/$LOGO" ]]; then
    aviso "falta docs/reporte/img/logo-tecnm.png: la portada lleva un recuadro con el texto 'Logo'"
    printf 'digraph{node[shape=box,width=1.6,height=1.6,fixedsize=true,label="Logo",fontname="Liberation Sans",fontsize=18,color=gray50,fontcolor=gray50];l}' \
        | dot -Tpng -Gdpi=200 -o "$R/img/generadas/logo-pendiente.png"
    LOGO="img/generadas/logo-pendiente.png"
fi
if grep -q "POR CONFIRMAR" "$R/datos.json"; then
    aviso "datos.json contiene 'POR CONFIRMAR': $(grep -o '"[a-z_]*": "POR CONFIRMAR"' "$R/datos.json" | tr '\n' ' ')"
fi

paso "Plantilla de estilos y documento"
python3 scripts/reporte/plantilla.py "$R/plantilla/referencia.docx"
TEMPORAL="$(mktemp -d)"
trap 'rm -rf "$TEMPORAL"' EXIT
python3 scripts/reporte/preparar.py "$R" "$LOGO" "$TEMPORAL/reporte.md"
pandoc "$TEMPORAL/reporte.md" -o "$SALIDA.docx" --reference-doc="$R/plantilla/referencia.docx" \
    --toc --toc-depth=3 --number-sections --columns=40 --resource-path="$R" --highlight-style=tango
echo "  docx: $(du -h "$SALIDA.docx" | cut -f1)"

paso "PDF (LibreOffice, con el indice actualizado)"
python3 scripts/reporte/docx_a_pdf.py "$SALIDA.docx" "$SALIDA.pdf" | sed 's#^#  #'

paso "Verificacion"
PAGINAS=$(pdfinfo "$SALIDA.pdf" | awk '/^Pages:/{print $2}')
ENTRADAS=$(pdftotext -l 6 "$SALIDA.pdf" - | grep -cE '\.{4,} *[0-9]+$' || true)
IMAGENES=$(pdfimages -list "$SALIDA.pdf" | awk 'NR > 2 && $3 == "image"' | wc -l)
echo "  paginas: $PAGINAS | entradas del indice con numero de pagina: $ENTRADAS | imagenes embebidas: $IMAGENES"
[[ "$ENTRADAS" -gt 0 ]] || falla "el indice del PDF no tiene numeros de pagina"
[[ "$IMAGENES" -gt 0 ]] || falla "el PDF no tiene imagenes embebidas"
printf '%sListo: %s.pdf%s' "$VERDE" "${SALIDA#"$RAIZ"/}" "$NORMAL"
[[ $AVISOS -gt 0 ]] && printf ' %s(%d aviso(s))%s' "$AMARILLO" "$AVISOS" "$NORMAL"
echo
