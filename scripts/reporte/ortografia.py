#!/usr/bin/env python3
"""Ortografia de la prosa del README y del documento tecnico.

Los identificadores del codigo no llevan acentos (regla del proyecto), pero la prosa si. Este modulo:
  - MAPA: palabras sin acento -> con acento, construido con hunspell (es_MX) a partir de sugerencias que solo difieren
    en diacriticos, revisado a mano (se excluyeron siglas como ID o ROI y las guias GUIA-nnnnnn);
  - acentuar(texto): corrige la prosa sin tocar bloques de codigo, spans `...`, comentarios HTML, URLs, rutas ni
    identificadores (palabras pegadas a ".", "_", "/" o a otra palabra), mas los casos ambiguos esta/esta y mas/mas;
  - --aplicar archivo...: corrige Markdown y JSON de datos (solo los campos de prosa);
  - --verificar archivo.txt: pasa hunspell (es_MX) y lista las palabras desconocidas que no estan en la lista de
    terminos tecnicos permitidos; sale con codigo 1 si hay alguna.
"""

import json
import re
import subprocess
import sys

MAPA = {
    "Ademas": "Además",
    "Analisis": "Análisis",
    "Arboles": "Árboles",
    "Auditoria": "Auditoría",
    "Cabria": "Cabría",
    "Calculo": "Cálculo",
    "Catalogo": "Catálogo",
    "Concentro": "Concentró",
    "Degenero": "Degeneró",
    "Dinamica": "Dinámica",
    "Dinamicas": "Dinámicas",
    "Entrego": "Entregó",
    "Estatica": "Estática",
    "Grafica": "Gráfica",
    "Graficas": "Gráficas",
    "Indice": "Índice",
    "Indices": "Índices",
    "Invalida": "Inválida",
    "Invalidas": "Inválidas",
    "Invalido": "Inválido",
    "Invalidos": "Inválidos",
    "Lanzo": "Lanzó",
    "Limite": "Límite",
    "Limites": "Límites",
    "Linea": "Línea",
    "Lineas": "Líneas",
    "Maquina": "Máquina",
    "Maquinas": "Máquinas",
    "Metrica": "Métrica",
    "Metricas": "Métricas",
    "Modulo": "Módulo",
    "Numero": "Número",
    "Numeros": "Números",
    "Pagina": "Página",
    "Paginas": "Páginas",
    "Perdida": "Pérdida",
    "Practica": "Práctica",
    "Provoco": "Provocó",
    "Publico": "Público",
    "Rapida": "Rápida",
    "Rapidas": "Rápidas",
    "Rapidos": "Rápidos",
    "Rubrica": "Rúbrica",
    "Rubricas": "Rúbricas",
    "Seria": "Sería",
    "Simultaneas": "Simultáneas",
    "Ultima": "Última",
    "Ultimas": "Últimas",
    "Ultimo": "Último",
    "Ultimos": "Últimos",
    "Validas": "Válidas",
    "Valido": "Válido",
    "Validos": "Válidos",
    "Venia": "Venía",
    "ademas": "además",
    "analisis": "análisis",
    "arboles": "árboles",
    "auditoria": "auditoría",
    "cabria": "cabría",
    "calculo": "cálculo",
    "catalogo": "catálogo",
    "concentro": "concentró",
    "degenero": "degeneró",
    "dinamica": "dinámica",
    "dinamicas": "dinámicas",
    "entrego": "entregó",
    "estatica": "estática",
    "grafica": "gráfica",
    "graficas": "gráficas",
    "indice": "índice",
    "indices": "índices",
    "invalida": "inválida",
    "invalidas": "inválidas",
    "invalido": "inválido",
    "invalidos": "inválidos",
    "lanzo": "lanzó",
    "limite": "límite",
    "limites": "límites",
    "linea": "línea",
    "lineas": "líneas",
    "maquina": "máquina",
    "maquinas": "máquinas",
    "metrica": "métrica",
    "metricas": "métricas",
    "modulo": "módulo",
    "numero": "número",
    "numeros": "números",
    "pagina": "página",
    "paginas": "páginas",
    "perdida": "pérdida",
    "practica": "práctica",
    "provoco": "provocó",
    "publico": "público",
    "rapida": "rápida",
    "rapidas": "rápidas",
    "rapidos": "rápidos",
    "rubrica": "rúbrica",
    "rubricas": "rúbricas",
    "seria": "sería",
    "simultaneas": "simultáneas",
    "ultima": "última",
    "ultimas": "últimas",
    "ultimo": "último",
    "ultimos": "últimos",
    "validas": "válidas",
    "valido": "válido",
    "validos": "válidos",
    "venia": "venía",
    "Academica": "Académica",
    "Almacen": "Almacén",
    "Animacion": "Animación",
    "Aplicacion": "Aplicación",
    "Aqui": "Aquí",
    "Arbol": "Árbol",
    "Asi": "Así",
    "Asignacion": "Asignación",
    "Asumio": "Asumió",
    "Atomica": "Atómica",
    "Autenticacion": "Autenticación",
    "Automatizacion": "Automatización",
    "Bitacora": "Bitácora",
    "Boton": "Botón",
    "Busqueda": "Búsqueda",
    "Busquedas": "Búsquedas",
    "Cancelacion": "Cancelación",
    "Catalogos": "Catálogos",
    "Circulos": "Círculos",
    "Codigo": "Código",
    "Coleccion": "Colección",
    "Colision": "Colisión",
    "Combinacion": "Combinación",
    "Comparacion": "Comparación",
    "Compilacion": "Compilación",
    "Composicion": "Composición",
    "Comun": "Común",
    "Conclusion": "Conclusión",
    "Confirmacion": "Confirmación",
    "Contrapresion": "Contrapresión",
    "Corria": "Corría",
    "Cuadratico": "Cuadrático",
    "Degradacion": "Degradación",
    "Demas": "Demás",
    "Demostracion": "Demostración",
    "Descripcion": "Descripción",
    "Detencion": "Detención",
    "Detras": "Detrás",
    "Dias": "Días",
    "Dinamica": "Dinámica",
    "Dinamico": "Dinámico",
    "Direccion": "Dirección",
    "Diseno": "Diseño",
    "Dispersion": "Dispersión",
    "Documentacion": "Documentación",
    "Economico": "Económico",
    "Ejecucion": "Ejecución",
    "Eliminacion": "Eliminación",
    "Empirica": "Empírica",
    "Empiricamente": "Empíricamente",
    "Empiricas": "Empíricas",
    "Empirico": "Empírico",
    "Envios": "Envíos",
    "Estan": "Están",
    "Estandar": "Estándar",
    "Estatico": "Estático",
    "Estaticos": "Estáticos",
    "Estimacion": "Estimación",
    "Estres": "Estrés",
    "Evaluan": "Evalúan",
    "Excepcion": "Excepción",
    "Explicacion": "Explicación",
    "Extraccion": "Extracción",
    "Extraido": "Extraído",
    "Fraccion": "Fracción",
    "Funcion": "Función",
    "Generacion": "Generación",
    "Guia": "Guía",
    "Guias": "Guías",
    "Heuristica": "Heurística",
    "Hexagonos": "Hexágonos",
    "Indexacion": "Indexación",
    "Ingenieria": "Ingeniería",
    "Insercion": "Inserción",
    "Integracion": "Integración",
    "Invalidos": "Inválidos",
    "Jerarquia": "Jerarquía",
    "Justificacion": "Justificación",
    "Liberacion": "Liberación",
    "Logaritmica": "Logarítmica",
    "Logaritmicos": "Logarítmicos",
    "Logica": "Lógica",
    "Logistica": "Logística",
    "Maxima": "Máxima",
    "Maximo": "Máximo",
    "Medicion": "Medición",
    "Menu": "Menú",
    "Menus": "Menús",
    "Metodos": "Métodos",
    "Mexico": "México",
    "Millon": "Millón",
    "Minima": "Mínima",
    "Minimas": "Mínimas",
    "Minimo": "Mínimo",
    "Minimos": "Mínimos",
    "Modulos": "Módulos",
    "Monticulo": "Montículo",
    "Mutacion": "Mutación",
    "Ningun": "Ningún",
    "Ocupacion": "Ocupación",
    "Opcion": "Opción",
    "Operacion": "Operación",
    "Paqueteria": "Paquetería",
    "Particion": "Partición",
    "Patron": "Patrón",
    "Pequena": "Pequeña",
    "Pequenos": "Pequeños",
    "Permutacion": "Permutación",
    "Peticion": "Petición",
    "Planeacion": "Planeación",
    "Podria": "Podría",
    "Preparacion": "Preparación",
    "Presentacion": "Presentación",
    "Priorizacion": "Priorización",
    "Proximamente": "Próximamente",
    "Rapido": "Rápido",
    "Razon": "Razón",
    "Recepcion": "Recepción",
    "Reconstruccion": "Reconstrucción",
    "Recursion": "Recursión",
    "Reduccion": "Reducción",
    "Refactorizacion": "Refactorización",
    "Reflexion": "Reflexión",
    "Relajacion": "Relajación",
    "Repeticion": "Repetición",
    "Requeriria": "Requeriría",
    "Restriccion": "Restricción",
    "Rotacion": "Rotación",
    "Sabado": "Sábado",
    "Seccion": "Sección",
    "Sesion": "Sesión",
    "Simulacion": "Simulación",
    "Simultaneos": "Simultáneos",
    "Sinteticos": "Sintéticos",
    "Solucion": "Solución",
    "Tamanos": "Tamaños",
    "Tambien": "También",
    "Tecnicas": "Técnicas",
    "Tecnico": "Técnico",
    "Tecnologico": "Tecnológico",
    "Teoria": "Teoría",
    "Teorica": "Teórica",
    "Teorico": "Teórico",
    "Teoricos": "Teóricos",
    "Todavia": "Todavía",
    "Transicion": "Transición",
    "Unica": "Única",
    "Vacia": "Vacía",
    "Vacio": "Vacío",
    "Validacion": "Validación",
    "Varian": "Varían",
    "Vehiculo": "Vehículo",
    "Vehiculos": "Vehículos",
    "Version": "Versión",
    "Vertice": "Vértice",
    "Vertices": "Vértices",
    "Vias": "Vías",
    "academica": "académica",
    "almacen": "almacén",
    "animacion": "animación",
    "aplicacion": "aplicación",
    "aqui": "aquí",
    "arbol": "árbol",
    "asi": "así",
    "asignacion": "asignación",
    "asumio": "asumió",
    "atomica": "atómica",
    "autenticacion": "autenticación",
    "automatizacion": "automatización",
    "bitacora": "bitácora",
    "boton": "botón",
    "busqueda": "búsqueda",
    "busquedas": "búsquedas",
    "cancelacion": "cancelación",
    "catalogos": "catálogos",
    "circulos": "círculos",
    "codigo": "código",
    "coleccion": "colección",
    "colision": "colisión",
    "combinacion": "combinación",
    "comparacion": "comparación",
    "compilacion": "compilación",
    "composicion": "composición",
    "comun": "común",
    "conclusion": "conclusión",
    "confirmacion": "confirmación",
    "contrapresion": "contrapresión",
    "corria": "corría",
    "cuadratico": "cuadrático",
    "demas": "demás",
    "demostracion": "demostración",
    "detencion": "detención",
    "detras": "detrás",
    "dia": "día",
    "dias": "días",
    "dinamica": "dinámica",
    "dinamico": "dinámico",
    "direccion": "dirección",
    "diseno": "diseño",
    "dispersion": "dispersión",
    "documentacion": "documentación",
    "economico": "económico",
    "ejecucion": "ejecución",
    "eliminacion": "eliminación",
    "empirica": "empírica",
    "empiricamente": "empíricamente",
    "empiricas": "empíricas",
    "empirico": "empírico",
    "envios": "envíos",
    "estan": "están",
    "estandar": "estándar",
    "estatico": "estático",
    "estaticos": "estáticos",
    "estimacion": "estimación",
    "evaluan": "evalúan",
    "excepcion": "excepción",
    "explicacion": "explicación",
    "extraccion": "extracción",
    "extraido": "extraído",
    "fraccion": "fracción",
    "funcion": "función",
    "generacion": "generación",
    "guia": "guía",
    "guias": "guías",
    "habiles": "hábiles",
    "heuristica": "heurística",
    "hexagonos": "hexágonos",
    "indexacion": "indexación",
    "ingenieria": "ingeniería",
    "insercion": "inserción",
    "integracion": "integración",
    "invalidos": "inválidos",
    "jerarquia": "jerarquía",
    "justificacion": "justificación",
    "liberacion": "liberación",
    "logaritmica": "logarítmica",
    "logaritmicos": "logarítmicos",
    "logica": "lógica",
    "logistica": "logística",
    "maxima": "máxima",
    "maximo": "máximo",
    "medicion": "medición",
    "menu": "menú",
    "menus": "menús",
    "metodos": "métodos",
    "millon": "millón",
    "minima": "mínima",
    "minimas": "mínimas",
    "minimo": "mínimo",
    "minimos": "mínimos",
    "modulos": "módulos",
    "monticulo": "montículo",
    "mutacion": "mutación",
    "ningun": "ningún",
    "ocupacion": "ocupación",
    "opcion": "opción",
    "operacion": "operación",
    "paqueteria": "paquetería",
    "particion": "partición",
    "patron": "patrón",
    "pequena": "pequeña",
    "pequenos": "pequeños",
    "permutacion": "permutación",
    "peticion": "petición",
    "planeacion": "planeación",
    "podria": "podría",
    "preparacion": "preparación",
    "presentacion": "presentación",
    "rapido": "rápido",
    "razon": "razón",
    "recepcion": "recepción",
    "reconstruccion": "reconstrucción",
    "recursion": "recursión",
    "reduccion": "reducción",
    "refactorizacion": "refactorización",
    "reflexion": "reflexión",
    "relajacion": "relajación",
    "repeticion": "repetición",
    "requeriria": "requeriría",
    "restriccion": "restricción",
    "rotacion": "rotación",
    "sabado": "sábado",
    "seccion": "sección",
    "sesion": "sesión",
    "simulacion": "simulación",
    "simultaneos": "simultáneos",
    "sinteticos": "sintéticos",
    "solucion": "solución",
    "tamanos": "tamaños",
    "tambien": "también",
    "tecnicas": "técnicas",
    "tecnico": "técnico",
    "teoria": "teoría",
    "teorica": "teórica",
    "teorico": "teórico",
    "teoricos": "teóricos",
    "todavia": "todavía",
    "transicion": "transición",
    "unica": "única",
    "vacia": "vacía",
    "vacio": "vacío",
    "validacion": "validación",
    "varian": "varían",
    "vehiculo": "vehículo",
    "vehiculos": "vehículos",
    "version": "versión",
    "vertice": "vértice",
    "vertices": "vértices",
    "vias": "vías",
}

# Campos de los JSON de datos que contienen codigo (no se tocan).
CAMPOS_CODIGO = {"archivos", "pruebas", "endpoints", "commits", "id", "prueba", "fuente", "_descripcion"}

# Archivos de datos que comparan contra la salida del programa: no se tocan.
EXCLUIDOS = ("escritorio_esperado.json",)

# "esta" es verbo (esta) cuando le sigue uno de estos; si no, es demostrativo.
VERBO_ESTA = r"(?:en|escrit[oa]|EnRuta|vac[ií]a|llena|lleno|listo|lista|activo|activa|cargado|cargada|registrad[oa]|pendiente|disponible|" \
             r"ordenad[oa]|definid[oa]|vigente|obsoleta|limpi[oa]|a|aqu[ií]|ah[ií]|cancelad[oa]|asignad[oa]|despachad[oa])"

RE_PROTEGIDO = re.compile(r"@(?:fig|tbl):[\w-]+|```.*?```|`[^`\n]*`|<!--.*?-->|\]\([^)]*\)|\{[#.][^}]*\}|https?://\S+|\$[^$\n]+\$", re.S)
RE_PALABRA = re.compile(r"(?<![\w./\\@#-])([A-Za-zÁÉÍÓÚáéíóúÑñÜü]+)(?![\w/\\]|\.\w|_|-\w)")


def _prosa(texto):
    texto = RE_PALABRA.sub(lambda m: MAPA.get(m.group(1), m.group(1)), texto)
    texto = re.sub(r"(?<![\w.])([Ee])sta(?=\s+" + VERBO_ESTA + r"\b)", r"\1stá", texto)
    texto = re.sub(r"(?<![\w.])([Ee])stan(?=\s+" + VERBO_ESTA + r"\b)", r"\1stán", texto)
    texto = re.sub(r"(?<![\w.])([Mm])as(?=\s)", r"\1ás", texto)
    texto = re.sub(r"(?<![\w.])([Aa])un(?=\s+(?:no|en|sin|sigue|siguen|tiene|provoca)\b)", r"\1ún", texto)
    texto = re.sub(r"(?<![\w.])que este(?= en base\b)", "que esté", texto)
    texto = re.sub(r"(?<![\w.])([Cc])ontinua(?!\w)(?<!ntegraci[oó]n continua)", r"\1ontinúa", texto)
    # interrogativos solo como encabezado (inicio de linea o de celda de tabla): "Que muestra" -> "Que muestra"
    texto = re.sub(r"(?m)(^|\| )Que(?= muestra\b| se pide\b)", r"\1Qué", texto)
    texto = re.sub(r"(?m)(^|\| )Donde(?= se cumple\b)", r"\1Dónde", texto)
    return texto


def acentuar(texto):
    """Corrige la prosa respetando el codigo (ver la documentacion del modulo)."""
    partes, fin = [], 0
    for m in RE_PROTEGIDO.finditer(texto):
        partes.append(_prosa(texto[fin:m.start()]))
        partes.append(m.group(0))
        fin = m.end()
    partes.append(_prosa(texto[fin:]))
    return "".join(partes)


def _json(o, clave=None):
    if isinstance(o, dict):
        return {k: (v if k in CAMPOS_CODIGO else _json(v, k)) for k, v in o.items()}
    if isinstance(o, list):
        return [_json(v, clave) for v in o]
    if isinstance(o, str):
        return acentuar(o)
    return o


def aplicar(ruta):
    with open(ruta, encoding="utf-8") as archivo:
        original = archivo.read()
    if ruta.endswith(EXCLUIDOS):
        return False
    if ruta.endswith(".json"):
        nuevo = json.dumps(_json(json.loads(original)), ensure_ascii=False, indent=2) + "\n"
    else:
        nuevo = acentuar(original)
    if nuevo != original:
        with open(ruta, "w", encoding="utf-8") as archivo:
            archivo.write(nuevo)
        return True
    return False


def verificar(ruta_texto, permitidas):
    salida = subprocess.run(["hunspell", "-d", "es_MX", "-l", ruta_texto], capture_output=True, text=True, check=True).stdout
    with open(permitidas, encoding="utf-8") as archivo:
        lista = {l.strip() for l in archivo if l.strip() and not l.startswith("#")}
    desconocidas = sorted({p for p in salida.split() if p not in lista and p.lower() not in lista and len(p) > 1})
    return desconocidas


def main():
    if len(sys.argv) >= 3 and sys.argv[1] == "--aplicar":
        cambiados = [r for r in sys.argv[2:] if aplicar(r)]
        print(f"  ortografia: {len(cambiados)} de {len(sys.argv) - 2} archivos corregidos")
    elif len(sys.argv) == 4 and sys.argv[1] == "--verificar":
        desconocidas = verificar(sys.argv[2], sys.argv[3])
        print(f"  ortografia: {len(desconocidas)} palabras desconocidas fuera de la lista de terminos tecnicos")
        for p in desconocidas:
            print("   - " + p)
        sys.exit(1 if desconocidas else 0)
    else:
        sys.exit("Uso: ortografia.py --aplicar <archivos...> | --verificar <texto.txt> <permitidas.txt>")


if __name__ == "__main__":
    main()
