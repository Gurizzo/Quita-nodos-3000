"""Genera "Quita nodos 3000/Iconos/icono.ico" (16, 32, 48 y 256 px) e icono.png (32 px)
a partir de assets/icono.svg.

Solo usa herramientas libres: Chrome o Edge en modo headless para dibujar el SVG,
ffmpeg para achicarlo y la biblioteca estándar de Python para armar el .ico.

Uso (desde la raíz del repo):  python assets/generar-icono.py
"""
import os
import shutil
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
SVG = RAIZ / "assets" / "icono.svg"
ICO = RAIZ / "Quita nodos 3000" / "Iconos" / "icono.ico"
PNG = ICO.with_suffix(".png")
LADO_PNG = 32  # imagen de los botones para elegir carpeta
TAMANIOS = [16, 32, 48, 256]
NAVEGADORES = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
]


def buscar_navegador():
    for ruta in NAVEGADORES:
        if os.path.exists(ruta):
            return ruta
    sys.exit("No se encontró Chrome ni Edge para dibujar el SVG.")


def dibujar_svg(carpeta, lado=1024):
    """Dibuja el SVG en un PNG de lado x lado con fondo transparente."""
    pagina = carpeta / "dibujo.html"
    pagina.write_text(
        "<!doctype html><html><head><style>html,body{margin:0;background:transparent}"
        f"img{{width:{lado}px;height:{lado}px;display:block}}</style></head>"
        f'<body><img src="{SVG.as_uri()}"></body></html>',
        encoding="utf-8",
    )
    png = carpeta / "grande.png"
    subprocess.run(
        [
            buscar_navegador(), "--headless=new", "--disable-gpu", "--hide-scrollbars",
            f"--user-data-dir={carpeta / 'perfil'}", "--default-background-color=00000000",
            f"--window-size={lado},{lado}", f"--screenshot={png}", pagina.as_uri(),
        ],
        check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
    )
    if not png.exists():
        sys.exit("El navegador no generó la captura del SVG.")
    return png


def achicar(png, lado, formato):
    """Devuelve los bytes del PNG achicado (formato 'png') o en BGRA crudo ('bgra')."""
    salida = ["-f", "image2pipe", "-vcodec", "png", "-"] if formato == "png" else \
        ["-f", "rawvideo", "-pix_fmt", "bgra", "-"]
    resultado = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(png), "-vf", f"scale={lado}:{lado}:flags=lanczos", *salida],
        check=True, capture_output=True,
    )
    return resultado.stdout


def entrada_bmp(bgra, lado):
    """Imagen de ícono clásica: DIB de 32 bits (de abajo hacia arriba) más máscara AND vacía."""
    cabecera = struct.pack("<IiiHHIIiiII", 40, lado, lado * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    fila = lado * 4
    pixeles = b"".join(bgra[i * fila:(i + 1) * fila] for i in reversed(range(lado)))
    fila_mascara = ((lado + 31) // 32) * 4
    return cabecera + pixeles + b"\x00" * fila_mascara * lado


def main():
    if shutil.which("ffmpeg") is None:
        sys.exit("Falta ffmpeg en el PATH.")
    with tempfile.TemporaryDirectory() as temporal:
        grande = dibujar_svg(Path(temporal))
        PNG.write_bytes(achicar(grande, LADO_PNG, "png"))
        imagenes = []
        for lado in TAMANIOS:
            if lado >= 256:
                imagenes.append((lado, achicar(grande, lado, "png")))
            else:
                imagenes.append((lado, entrada_bmp(achicar(grande, lado, "bgra"), lado)))

    contenido = struct.pack("<HHH", 0, 1, len(imagenes))
    desplazamiento = 6 + 16 * len(imagenes)
    datos = b""
    for lado, imagen in imagenes:
        medida = 0 if lado >= 256 else lado
        contenido += struct.pack("<BBBBHHII", medida, medida, 0, 0, 1, 32, len(imagen), desplazamiento)
        desplazamiento += len(imagen)
        datos += imagen
    ICO.write_bytes(contenido + datos)
    print(f"Generado {ICO.relative_to(RAIZ)} ({', '.join(str(t) for t in TAMANIOS)} px)")
    print(f"Generado {PNG.relative_to(RAIZ)} ({LADO_PNG} px)")


if __name__ == "__main__":
    main()
