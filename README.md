# Quita-nodos-3000
Aplicacion de escritorio para eliminar nodos de xmls pertenecientes a una carpeta, dejando el xml modificado sin los nodos deseados en la carpeta de salida.
La aplicacion lee la forma de borrar los nodos con ordenes xpath, usar de ejemplo: https://www.easycodeforall.com/generate-xpath.html

Ícono: diseño propio (carpeta con la etiqueta `</>` de XML y un círculo rojo de "quitar"), dibujado a mano en `assets/icono.svg`. Para regenerar `Iconos/icono.ico` e `Iconos/icono.png`: `python assets/generar-icono.py` (necesita Chrome o Edge y ffmpeg).
## Compilar
Necesita Windows y el SDK de .NET 6 o más nuevo (el proyecto apunta a `net6.0-windows`; para correrla hace falta el runtime de escritorio de .NET 6).

```
dotnet build -c Release
```

El ejecutable queda en `Quita nodos 3000/bin/Release/net6.0-windows/`.

Recomiendo descargar el zip y los dos archivos que en el se encuentran en una carpeta, ya que actualmente esta como una aplicacion portable.

<h2>VERSION ALPHA</h2>
Notas: permite eliminar todos los nodos especificados en las reglas (eso incluye casos en los que se repite el mismo nodo en varios lugares del xml)
https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/0.1.0
