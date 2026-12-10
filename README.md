# Quita nodos 3000

App de escritorio para Windows que **quita nodos de muchos XML a la vez**. Se elige una carpeta de entrada, se cargan una o más expresiones XPath y la app recorre todos los `.xml` de la carpeta, les borra cada nodo que coincida (todas las veces que aparezca) y guarda el resultado en una carpeta de salida. Los archivos originales no se tocan.

La hice el 13/03/2022, en un solo día, para resolver ese trabajo repetitivo con una herramienta propia en vez de editar cada XML a mano. Salió como versión alfa ([release 0.1.0](https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/0.1.0)), con la idea de mejorar después el diseño y sumarle funciones.

## Demo
Las dos versiones haciendo lo mismo: carpeta de prueba con XML inventados, dos XPath (`//notaInterna` y `/pedido/direccion`) y **Ejecutar**.

### Sin IA
El código original de 2022 ([rama `codigo-sin-ia-legacy`](https://github.com/Gurizzo/Quita-nodos-3000/tree/codigo-sin-ia-legacy)).

![Demo de la versión sin IA](docs/demo-sin-ia.gif)

Descarga: [QuitaNodos3000-sin-ia.zip](https://github.com/Gurizzo/Quita-nodos-3000/releases/download/sin-ia/QuitaNodos3000-sin-ia.zip) (Release [Versión original (sin IA)](https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/sin-ia)).

### Con IA
La versión actual de `master`, con ícono propio y la compilación arreglada.

![Demo de la versión con IA](docs/demo.gif)

Descarga: [QuitaNodos3000-v1.0.0.zip](https://github.com/Gurizzo/Quita-nodos-3000/releases/download/v1.0.0/QuitaNodos3000-v1.0.0.zip) (Release [v1.0.0](https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/v1.0.0)).

Los dos `.zip` traen un `.exe` autocontenido para Windows de 64 bits: se descomprime y se abre, sin instalar .NET.

## Temas que trabaja
- **WPF y XAML**: ventana armada con `Grid`, `TextBox`, `ListBox` y botones con imagen; eventos en el code-behind (`MainWindow.xaml`, `MainWindow.xaml.cs`).
- **XML con `XmlDocument` y XPath**: carga de cada archivo, búsqueda con `SelectSingleNode` y borrado con `ParentNode.RemoveChild`, repitiendo hasta que no quede ningún nodo que coincida (`Servicios.QuitarNodos`).
- **Recorrido de carpetas y archivos**: `Directory.GetFiles(carpeta, "*.xml")` y guardado con un nombre único (`Guid`) para no pisar nada (`Servicios.cs`).
- **Serialización XML**: la configuración (carpetas y lista de XPath) se guarda y se carga con `XmlSerializer` y atributos `[XmlRoot]` / `[XmlElement]` (`Configuracion.cs`).
- **Diálogos**: `FolderBrowserDialog` de Windows Forms dentro de una app WPF para elegir carpetas, y `MessageBox` para avisos y errores (`MainWindow.xaml.cs`).
- **Manejo de errores**: `try/catch` en cada acción, mostrando el mensaje en pantalla en lugar de cerrar la app.

## Stack
- C# con WPF, .NET 6 (`net6.0-windows`), con Windows Forms habilitado solo para el diálogo de carpetas.
- Sin dependencias externas: solo la biblioteca estándar de .NET (`System.Xml`).

## Estructura
```
Quita nodos 3000.sln
Quita nodos 3000/
  MainWindow.xaml(.cs)   ventana y eventos de los botones
  Servicios.cs           QuitarNodos: la lógica que recorre los XML y quita los nodos
  Configuracion.cs       guarda y carga configuracion.xml junto al ejecutable
  Iconos/                ícono de la app y de los botones
assets/
  icono.svg              dibujo original del ícono
  generar-icono.py       genera Iconos/icono.ico e icono.png desde el SVG
```

## Compilar
Necesita Windows y el SDK de .NET 6 o más nuevo; para correrla hace falta el runtime de escritorio de .NET 6.

```
dotnet build -c Release
```

El ejecutable queda en `Quita nodos 3000/bin/Release/net6.0-windows/`. Para armar el `.exe` autocontenido de los Releases:

```
dotnet publish "Quita nodos 3000/Quita nodos 3000.csproj" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publicar
```

También se puede bajar ya compilada (ver **Demo**): descomprimir el `.zip` en una carpeta y abrir el `.exe` (es portable, no se instala).

## Cómo se usa
1. En **Localizacion inicial**, elegir con el botón de carpeta (o escribir) la carpeta con los XML.
2. En **Localizacion final**, la carpeta donde se van a guardar los resultados.
3. Escribir una expresión XPath y apretar **Agregar xpath**. Se pueden cargar varias; **Eliminar seleccion** saca la marcada.
4. Apretar **Ejecutar**. Por cada XML de entrada aparece uno nuevo en la carpeta final, sin los nodos indicados.
5. **Guardar** recuerda las carpetas y los XPath para la próxima vez.

Ejemplo: con el XPath `//notaInterna`, este archivo

```xml
<pedido>
  <cliente>Cliente Ejemplo</cliente>
  <notaInterna>no va</notaInterna>
  <items>
    <item><nombre>Lapiz</nombre><notaInterna>tampoco</notaInterna></item>
  </items>
</pedido>
```

queda así en la carpeta final:

```xml
<pedido>
  <cliente>Cliente Ejemplo</cliente>
  <items>
    <item>
      <nombre>Lapiz</nombre>
    </item>
  </items>
</pedido>
```

Para armar expresiones XPath sirve un generador como https://www.easycodeforall.com/generate-xpath.html.

## Limitaciones
- Solo lee los `.xml` de la carpeta elegida, no los de sus subcarpetas.
- Los archivos de salida se llaman con un GUID, no con el nombre original.
- Si un XPath está mal escrito o un XML está roto, la tarea se corta con un mensaje de error y los archivos que ya se procesaron quedan en la salida.
- Si se cancela el diálogo de carpeta, el campo queda vacío.
- La configuración se guarda junto al ejecutable, así que necesita permiso de escritura en esa carpeta.
- Apunta a .NET 6, que ya no tiene soporte de Microsoft.
- El diseño de la ventana es de tamaño fijo y básico (era una versión alfa).

## Código original (sin IA)
El código tal como lo escribí en 2022, sin ayuda de IA, está en la rama [`codigo-sin-ia-legacy`](https://github.com/Gurizzo/Quita-nodos-3000/tree/codigo-sin-ia-legacy).

Desde el 10/12/2026, con ayuda de IA, se cambió el ícono de terceros por uno propio (`assets/icono.svg`), se arregló la compilación agregando `UseWindowsForms` al proyecto y se documentó el repo (este README y `CLAUDE.md`). La lógica de la app no cambió.
