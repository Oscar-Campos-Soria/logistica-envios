#!/usr/bin/env python3
"""Verifica la consistencia entre los modelos del documento de AMSI y el codigo, y escribe la matriz de consistencia.

Comprueba contra src/ (sale con codigo 1 si algo no existe):
  - manifiestos docs/amsi/diagramas/*.elementos.json (DFD, ER, arbol de decision, navegacion): clases, metodos, campos,
    propiedades, endpoints y textos, con las mismas reglas que scripts/reporte/verificar_diagramas.py;
  - balanceo de los DFD: los flujos externos del contexto son los del nivel 1, y la frontera de cada nivel 2 son los
    flujos que el nivel 1 asigna a su proceso padre;
  - anotaciones de los .puml escritos a mano: ' @metodo Clase.Metodo, ' @endpoint VERBO /ruta, ' @campo Clase._campo,
    ' @clase Clase, ' @estado Estado, ' @texto archivo texto;
  - diagramas de secuencia: cada participante ":Clase" existe y cada mensaje "Metodo(...)" esta declarado en la clase
    del participante que lo recibe (los mensajes HTTP y los de retorno no se verifican);
  - diagrama de clases: cada clase y enumeracion existe, cada atributo es una propiedad y cada operacion un metodo de
    su clase, y los valores de cada enumeracion son exactamente los del codigo;
  - estados: las transiciones de estados_pedido.puml son exactamente las de la matriz de TransicionesPedido.cs y los
    estados de estados_vehiculo.puml son los de EstadoVehiculo;
  - componentes: cada componente es un proyecto y cada «use» un ProjectReference real.
Escribe docs/amsi/generado/consistencia.md (elemento modelado -> archivo -> prueba).

Uso: python3 scripts/amsi/verificar_modelos.py
"""

import glob
import json
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(RAIZ, "scripts", "reporte"))
import verificar_diagramas as base  # noqa: E402

DIAGRAMAS = os.path.join(RAIZ, "docs", "amsi", "diagramas")
GENERADO = os.path.join(RAIZ, "docs", "amsi", "generado")
RE_PARTICIPANTE = re.compile(r'^\s*(?:participant|actor)\s+"([^"]+)"\s+as\s+(\w+)', re.M)
RE_MENSAJE = re.compile(r"^\s*(\w+)\s+->\s+(\w+)\s*:\s*([A-Za-z_]\w*)\s*(?:<[^>]*>)?\(", re.M)
RE_ANOTACION = re.compile(r"^'\s*@(metodo|endpoint|campo|clase|estado|texto)\s+(.+?)\s*$", re.M)


def pruebas():
    """Texto de todas las pruebas, por archivo, para encontrar la prueba que ejercita una clase."""
    textos = {}
    for ruta in glob.glob(os.path.join(RAIZ, "tests", "**", "*.cs"), recursive=True):
        if f"{os.sep}obj{os.sep}" not in ruta and f"{os.sep}bin{os.sep}" not in ruta:
            textos[ruta] = open(ruta, encoding="utf-8").read()
    return textos


def declarado_en(clase, nombre, archivos, tipos, patron):
    return any(re.search(patron(nombre), archivos[r], re.M) for r in tipos.get(clase, []))


def es_metodo(clase, nombre, archivos, tipos):
    return declarado_en(clase, nombre, archivos, tipos, lambda n: r"^\s*[\w<>\[\],?.() ]*[\w>\]?)]\s+" + re.escape(n) + r"\s*(<[^>]*>)?\s*\(")


def es_propiedad(clase, nombre, archivos, tipos):
    return declarado_en(clase, nombre, archivos, tipos, lambda n: r"\b" + re.escape(n) + r"\b\s*(\{|=>|[,)])")


def valores_enum(nombre, archivos, tipos):
    for ruta in tipos.get(nombre, []):
        m = re.search(r"enum\s+" + nombre + r"\s*\{([^}]*)\}", archivos[ruta])
        if m:
            return set(re.findall(r"^\s*(\w+)\s*(?:=\s*\d+)?\s*,?\s*$", m.group(1), re.M))
    return set()


def anotaciones(texto, archivos, tipos, rutas, faltas, nombre):
    total = 0
    for tipo, valor in RE_ANOTACION.findall(texto):
        total += 1
        manifiesto = {"metodo": {"metodos": [valor]}, "endpoint": {"endpoints": [valor]}, "clase": {"clases": [valor]},
                      "campo": {"campos": [valor.split(".", 1)]}, "texto": {"textos": [valor.split(" ", 1)]}}.get(tipo)
        if tipo == "estado":
            if valor not in valores_enum("EstadoPedido", archivos, tipos):
                faltas.append(f"estado {valor} ({nombre})")
            continue
        antes = len(faltas)
        base.verificar(manifiesto, archivos, tipos, rutas, faltas)
        for k in range(antes, len(faltas)):
            faltas[k] += f" ({nombre})"
    return total


def secuencia(texto, archivos, tipos, faltas, nombre):
    total = 0
    clases = {}
    for etiqueta, alias in RE_PARTICIPANTE.findall(texto):
        if etiqueta.startswith(":"):
            clase = etiqueta[1:].replace("\\n", "")
            clases[alias] = clase
            total += 1
            if clase not in tipos:
                faltas.append(f"participante {clase} ({nombre})")
    for _, destino, metodo in RE_MENSAJE.findall(texto):
        if destino in clases and metodo not in ("POST", "GET", "PUT", "DELETE"):
            total += 1
            if not es_metodo(clases[destino], metodo, archivos, tipos):
                faltas.append(f"mensaje {clases[destino]}.{metodo} ({nombre})")
    return total


def clases_dominio(texto, archivos, tipos, faltas):
    total = 0
    for tipo, nombre, cuerpo in re.findall(r"^(class|enum)\s+(\w+)[^{\n]*\{([^}]*)\}", texto, re.M):
        total += 1
        if nombre not in tipos:
            faltas.append(f"clase {nombre} (clases_dominio)")
            continue
        if tipo == "enum":
            dibujados = {l.strip() for l in cuerpo.strip().splitlines() if l.strip()}
            if dibujados != valores_enum(nombre, archivos, tipos):
                faltas.append(f"valores de {nombre}: {sorted(dibujados ^ valores_enum(nombre, archivos, tipos))} (clases_dominio)")
            continue
        for linea in cuerpo.strip().splitlines():
            m = re.match(r"\s*[+\-#]\s*(\w+)\s*(\()?", linea)
            if not m:
                continue
            total += 1
            ok = es_metodo(nombre, m.group(1), archivos, tipos) if m.group(2) else es_propiedad(nombre, m.group(1), archivos, tipos)
            if not ok:
                faltas.append(f"{'operacion' if m.group(2) else 'atributo'} {nombre}.{m.group(1)} (clases_dominio)")
    return total


def estados(archivos, tipos, faltas):
    codigo = next(t for r, t in archivos.items() if r.endswith("TransicionesPedido.cs"))
    matriz = set(re.findall(r"Permitir\(m, EstadoPedido\.(\w+), EstadoPedido\.(\w+)\)", codigo))
    texto = open(os.path.join(DIAGRAMAS, "estados_pedido.puml"), encoding="utf-8").read()
    dibujo = set(re.findall(r"^(\w+) --> (\w+) :", texto, re.M))
    for a, b in sorted(matriz ^ dibujo):
        faltas.append(f"transicion {a} -> {b} ({'falta en el diagrama' if (a, b) in matriz else 'no existe en el codigo'})")
    vehiculo = open(os.path.join(DIAGRAMAS, "estados_vehiculo.puml"), encoding="utf-8").read()
    dibujados = {x for par in re.findall(r"^(\w+) --> (\w+)", vehiculo, re.M) for x in par}
    if dibujados != valores_enum("EstadoVehiculo", archivos, tipos):
        faltas.append(f"estados del vehiculo: {sorted(dibujados ^ valores_enum('EstadoVehiculo', archivos, tipos))}")
    return len(matriz) + len(dibujados)


def componentes(faltas):
    texto = open(os.path.join(DIAGRAMAS, "componentes.puml"), encoding="utf-8").read()
    alias = dict((a, n) for n, a in re.findall(r'component "([\w.]+)" as (\w+)', texto))
    total = 0
    for nombre in alias.values():
        total += 1
        if not glob.glob(os.path.join(RAIZ, "*", nombre, nombre + ".csproj")):
            faltas.append(f"componente {nombre}")
    for a, b in re.findall(r"^(\w+) \.\.> (\w+)", texto, re.M):
        if a in alias and b in alias:
            total += 1
            csproj = glob.glob(os.path.join(RAIZ, "*", alias[a], alias[a] + ".csproj"))[0]
            if f"{alias[b]}.csproj" not in open(csproj, encoding="utf-8").read():
                faltas.append(f"dependencia {alias[a]} -> {alias[b]}")
    return total


def balanceo(faltas):
    leer = lambda n: json.load(open(os.path.join(DIAGRAMAS, n), encoding="utf-8"))  # noqa: E731
    total = 1
    if leer("dfd_contexto.elementos.json")["flujos_externos"] != leer("dfd_nivel1.elementos.json")["flujos_externos"]:
        faltas.append("balanceo: los flujos externos del nivel 1 no son los del contexto")
    flujos = leer("dfd_balanceo.json")["flujos_nivel1"]
    for nombre in ("dfd_nivel2_despacho", "dfd_nivel2_rutas"):
        total += 1
        datos = leer(nombre + ".elementos.json")
        esperados = sorted([otro, sentido, rotulo] for p, otro, sentido, rotulo in flujos if p == datos["proceso_padre"])
        if esperados != datos["frontera"]:
            faltas.append(f"balanceo de {nombre}: frontera {datos['frontera']} contra nivel 1 {esperados}")
    return total


def archivo_de(clase, tipos):
    rutas = tipos.get(clase, [])
    return os.path.relpath(rutas[0], RAIZ) if rutas else "—"


def clases_de_prueba(textos):
    """Divide cada archivo de pruebas en sus clases «...Tests» (un archivo puede tener varias): {clase: texto}."""
    bloques = {}
    for ruta, texto in sorted(textos.items()):
        marcas = list(re.finditer(r"\bclass (\w+Tests)\b", texto))
        for k, marca in enumerate(marcas):
            fin = marcas[k + 1].start() if k + 1 < len(marcas) else len(texto)
            bloques[marca.group(1)] = texto[marca.start():fin]
    return bloques


def prueba_de(clase, textos, metodo=None):
    """Clase de prueba representativa: la que se llama como la clase; si no existe, la que mas invoca el metodo (cuando
    se da) entre las que mencionan la clase y, en su defecto, la que mas menciona la clase."""
    bloques = clases_de_prueba(textos)
    if clase + "Tests" in bloques:
        return clase + "Tests"
    for patron in ([r"\." + metodo + r"\("] if metodo else []) + [r"\b" + clase + r"\b"]:
        # solo cuentan las clases que mencionan la clase: un metodo comun (Agregar) no debe llevar a otra clase
        conteos = sorted(((len(re.findall(patron, texto)), nombre) for nombre, texto in bloques.items()
                          if re.search(r"\b" + clase + r"\b", texto)), key=lambda c: (-c[0], c[1]))
        if conteos and conteos[0][0] > 0:
            return conteos[0][1]
    return "—"


def consistencia(archivos, tipos, textos):
    filas = ["| Elemento modelado | Modelo | Implementación (archivo) | Prueba |", "|--------------------|-------------|--------------------------|------------------|"]
    with open(os.path.join(RAIZ, "docs", "reporte", "datos", "casos_uso.json"), encoding="utf-8") as archivo:
        casos = json.load(archivo)["casos"]
    for c in casos:
        if c["metodos"]:
            clase = c["metodos"][0].split(".")[0]
            filas.append(f"| {c['id']} {c['nombre']} | Caso de uso | `{archivo_de(clase, tipos)}` (`{c['metodos'][0]}`) | `{prueba_de(clase, textos, c['metodos'][0].split('.')[1])}` |")
    import dfd

    for ident, (nombre, clase) in dfd.PROCESOS.items():
        filas.append(f"| {ident} {nombre} | Proceso del DFD | `{archivo_de(clase, tipos)}` | `{prueba_de(clase, textos)}` |")
    for ident, (nombre, clase) in dfd.ALMACENES.items():
        filas.append(f"| {ident} {nombre} | Almacén del DFD | `{archivo_de(clase, tipos)}` | `{prueba_de(clase, textos)}` |")
    texto = open(os.path.join(DIAGRAMAS, "clases_dominio.puml"), encoding="utf-8").read()
    for tipo, nombre in re.findall(r"^(class|enum)\s+(\w+)", texto, re.M):
        filas.append(f"| {nombre} | {'Clase' if tipo == 'class' else 'Enumeración'} del dominio | `{archivo_de(nombre, tipos)}` | `{prueba_de(nombre, textos)}` |")
    for estado in sorted(valores_enum("EstadoPedido", archivos, tipos)):
        filas.append(f"| Estado {estado} | Estados del pedido | `{archivo_de('TransicionesPedido', tipos)}` | `{prueba_de('TransicionesPedido', textos)}` |")
    os.makedirs(GENERADO, exist_ok=True)
    with open(os.path.join(GENERADO, "consistencia.md"), "w", encoding="utf-8") as archivo:
        archivo.write("<!-- Generado por scripts/amsi/verificar_modelos.py. No editar a mano. -->\n\n" + "\n".join(filas)
                      + "\n\n: Matriz de consistencia entre los elementos modelados, su implementación y su prueba (scripts/amsi/verificar_modelos.py). {#tbl:consistencia}\n")
    return len(filas) - 2


def main():
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    archivos = base.fuentes()
    tipos = base.indice_tipos(archivos)
    rutas = base.endpoints(archivos)
    faltas, total = [], 0
    for ruta in sorted(glob.glob(os.path.join(DIAGRAMAS, "*.elementos.json"))):
        antes = len(faltas)
        total += base.verificar(json.load(open(ruta, encoding="utf-8")), archivos, tipos, rutas, faltas)
        for k in range(antes, len(faltas)):
            faltas[k] += f" ({os.path.basename(ruta).replace('.elementos.json', '')})"
    for ruta in sorted(glob.glob(os.path.join(DIAGRAMAS, "*.puml"))):
        nombre = os.path.basename(ruta)[:-5]
        texto = open(ruta, encoding="utf-8").read()
        total += anotaciones(texto, archivos, tipos, rutas, faltas, nombre)
        if nombre.startswith("secuencia_"):
            total += secuencia(texto, archivos, tipos, faltas, nombre)
    total += clases_dominio(open(os.path.join(DIAGRAMAS, "clases_dominio.puml"), encoding="utf-8").read(), archivos, tipos, faltas)
    total += estados(archivos, tipos, faltas)
    total += componentes(faltas)
    total += balanceo(faltas)
    filas = consistencia(archivos, tipos, pruebas())
    for falta in faltas:
        print(f"  FALTA {falta}")
    print(f"  modelos verificados: {total} elementos comprobados contra el código, {len(faltas)} faltantes; "
          f"matriz de consistencia con {filas} filas")
    sys.exit(1 if faltas else 0)


if __name__ == "__main__":
    main()
