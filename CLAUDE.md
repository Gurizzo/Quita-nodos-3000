# Quita-nodos-3000

App de escritorio WPF (2022, repo público) que recorre los `.xml` de una carpeta, les quita los nodos que indican una lista de XPath y guarda cada resultado en la carpeta de salida con un nombre GUID. Los originales no se tocan.

## Compilar y correr
- Requiere Windows y SDK de .NET 6 o más nuevo. Target: `net6.0-windows` (fuera de soporte; el aviso NETSDK1138 es esperado).
- `dotnet build -c Release` → `Quita nodos 3000/bin/Release/net6.0-windows/Quita nodos 3000.exe`.
- No hay pruebas automatizadas ni CI.

## Probar
Con XML inventados en una carpeta de prueba (nada de datos reales):
1. Elegir carpeta inicial y final (botones con el ícono, o escribir la ruta).
2. Agregar XPath, por ejemplo `//notaInterna`, y apretar **Ejecutar**.
3. Revisar que en la carpeta final aparezca un `.xml` por cada entrada sin esos nodos, y que la carpeta inicial quede igual.

## Estructura
- `Quita nodos 3000/MainWindow.xaml(.cs)`: ventana y eventos. Elige carpetas con `FolderBrowserDialog` de Windows Forms.
- `Quita nodos 3000/Servicios.cs`: `QuitarNodos`, la lógica de quitar nodos.
- `Quita nodos 3000/Configuracion.cs`: guarda/carga `configuracion.xml` junto al ejecutable (carpetas y XPath).
- `Quita nodos 3000/Iconos/`: ícono de la app y de los botones; se generan desde `assets/icono.svg` con `assets/generar-icono.py`.

## Decisiones
- La rama `codigo-sin-ia-legacy` guarda el código original de 2022, hecho sin IA (commit 498f812). No se toca; el README la enlaza.
- `UseWindowsForms` en el `.csproj` (además de `UseWPF`) por el `FolderBrowserDialog`. El `OpenFolderDialog` nativo de WPF necesita .NET 8: no se subió de framework.
- Los `MessageBox` van calificados como `System.Windows.MessageBox` para no chocar con el de WinForms.

## Pendientes
- Subir a un .NET con soporte (8 o más) y, con eso, pasar a `OpenFolderDialog`.
- Avisos de nulabilidad (CS86xx) existentes en `Configuracion.cs`, `Servicios.cs` y `MainWindow.xaml.cs`.
- Si se cancela el diálogo de carpeta, el campo queda vacío.
