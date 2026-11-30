#!/usr/bin/env bash
# Genera el documento tecnico: docs/reporte/salida/Reporte_Tecnico_Logistica.docx y .pdf
#
# Pasos: compila (Release), exporta los diagramas DOT desde los objetos reales (--exportar-diagramas: red, AVL, hash,
# estados y diagramas de clases por reflexion) y la arquitectura desde los .csproj, los renderiza a PNG, copia las
# graficas del banco, genera las tablas de complejidad desde la documentacion XML, captura la salida de la demo,
# verifica la trazabilidad (requerimientos, riesgos y casos de prueba contra archivos, pruebas, endpoints y commits
# reales) y genera el bloque de Ingenieria de Software (costo/beneficio, riesgos, Gantt, secuencia, tablas), arma la
# plantilla de estilos, une las secciones (portada desde datos.json, figuras y tablas numeradas), convierte con pandoc a
# .docx y con LibreOffice a PDF actualizando el indice.
#
# Uso: bash scripts/generar_reporte.sh [--con-pruebas]
#   --con-pruebas  ademas vuelve a capturar en docs/reporte/fuentes/ el conteo de pruebas, el resultado de cada prueba
#                  (resultados_pruebas.tsv, desde el TRX), la cobertura, las metricas de codigo y las salidas de las
#                  pruebas que se citan (tarda unos minutos mas).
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
python3 scripts/reporte/pruebas_escritorio.py \
    || falla "las pruebas de escritorio: lo esperado a mano (datos/escritorio_esperado.json) y lo obtenido por el programa difieren"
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
    TRX="$(mktemp -d)"
    dotnet test Logistica.slnx --logger "trx;LogFileName=pruebas.trx" --results-directory "$TRX" 2>&1 | tail -1 > "$R/fuentes/pruebas.txt"
    python3 scripts/reporte/tablas_trazabilidad.py --desde-trx "$(find "$TRX" -name pruebas.trx | head -1)"
    rm -rf "$TRX"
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

{ echo "<!-- Generado por scripts/generar_reporte.sh desde docs/reporte/fuentes/cobertura.txt (scripts/cobertura.py). -->"; echo
  grep '^|' "$R/fuentes/cobertura.txt" | sed 's/^| proyecto | lineas | % lineas | ramas | % ramas |$/| Proyecto | Líneas | % líneas | Ramas | % ramas |/'
  echo; echo ": Cobertura de código por proyecto (scripts/cobertura.py sobre el reporte de coverlet). {#tbl:cobertura}"
} > "$R/generado/cobertura.md"

paso "Bloque de Ingenieria de Software"
python3 scripts/reporte/verificar_trazabilidad.py || falla "la trazabilidad cita archivos, pruebas, endpoints o commits que no existen"
python3 scripts/reporte/costo_beneficio.py > "$R/fuentes/costo_beneficio.txt"
echo "  costo/beneficio: $(grep -c . "$R/fuentes/costo_beneficio.txt") lineas en docs/reporte/fuentes/costo_beneficio.txt"
python3 scripts/reporte/riesgos.py | tail -1
python3 scripts/reporte/gantt.py | head -1
python3 scripts/reporte/secuencia.py
python3 scripts/reporte/tablas_trazabilidad.py | grep -v AVISO
[[ -s "$R/fuentes/resultados_pruebas.tsv" ]] || aviso "sin docs/reporte/fuentes/resultados_pruebas.tsv: los casos de prueba quedan 'Sin ejecutar' (use --con-pruebas)"

CAPTURAS=("$R"/img/capturas/*.png)
if [[ -e "${CAPTURAS[0]}" ]]; then
    { echo "<!-- Generado por scripts/generar_reporte.sh desde docs/reporte/img/capturas/. -->"; echo
      for captura in "${CAPTURAS[@]}"; do
          nombre="$(basename "${captura%.png}")"
          descripcion="$(sed -E 's/^[0-9]+[-_ ]*//; s/[-_]+/ /g' <<< "$nombre")"
          echo "![Versión web local, página ${descripcion}.](img/capturas/$(basename "$captura")){#fig:captura-${nombre//[^A-Za-z0-9]/-} width=15cm}"; echo
      done; } > "$R/generado/capturas.md"
    echo "  capturas de la web: ${#CAPTURAS[@]}"
else
    aviso "no hay capturas en docs/reporte/img/capturas/*.png: la seccion 08 lleva el texto '[Captura pendiente]'"
    printf 'digraph{node[shape=box,width=5,height=2.6,fixedsize=true,label="[Captura pendiente]",fontname="Liberation Sans",fontsize=22,color=gray50,fontcolor=gray40,style=dashed];c}' \
        | dot -Tpng -Gdpi=150 -o "$R/img/generadas/captura-pendiente.png"
    { echo "<!-- Generado por scripts/generar_reporte.sh: aun no hay capturas en docs/reporte/img/capturas/. -->"; echo
      echo "[Captura pendiente]"; echo
      echo "![Versión web local (página Red y rutas con Dijkstra animado). [Captura pendiente].](img/generadas/captura-pendiente.png){#fig:captura-web width=9cm}"
    } > "$R/generado/capturas.md"
fi

VIDEO="$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1], encoding="utf-8")).get("video_url", "").strip())' "$R/datos.json")"
python3 - "$VIDEO" <<'PY'
import re, sys
url = sys.argv[1]
texto = open("README.md", encoding="utf-8").read()
nuevo = re.sub(r"^Video demostrativo: .*$", f"Video demostrativo: {url or '[enlace pendiente]'}", texto, count=1, flags=re.M)
if nuevo != texto:
    open("README.md", "w", encoding="utf-8").write(nuevo)
PY
[[ -n "$VIDEO" ]] || aviso "datos.json no tiene \"video_url\": el documento y el README dicen 'Video demostrativo: [enlace pendiente]'"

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
