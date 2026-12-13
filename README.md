# Quita nodos 3000

App de escritorio para Windows que **quita nodos de muchos XML a la vez**. Cada **perfil** une una carpeta de entrada, una de salida y una lista de nodos a quitar (expresiones XPath). Un **servicio de Windows** vigila las carpetas y procesa cada XML apenas llega (o cada tantos minutos), y los nodos se pueden elegir con casillas a partir de un **XML de ejemplo**. Los archivos originales no se tocan.

La primera versión la hice el 13/03/2022, en un solo día, para resolver ese trabajo repetitivo con una herramienta propia en vez de editar cada XML a mano. Salió como versión alfa ([release 0.1.0](https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/0.1.0)), con la idea de mejorar después el diseño y sumarle funciones. La versión 2.0 es esa mejora.

## Demo

### Sin IA
El código original de 2022 ([rama `codigo-sin-ia-legacy`](https://github.com/Gurizzo/Quita-nodos-3000/tree/codigo-sin-ia-legacy)): carpeta de prueba con XML inventados, dos XPath (`//notaInterna` y `/pedido/direccion`) y **Ejecutar**.

![Demo de la versión sin IA](docs/demo-sin-ia.gif)

Descarga: [QuitaNodos3000-sin-ia.zip](https://github.com/Gurizzo/Quita-nodos-3000/releases/download/sin-ia/QuitaNodos3000-sin-ia.zip) (Release [Versión original (sin IA)](https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/sin-ia)).

### Con IA (versión 2.0)
Se crea el perfil «Facturas», se carga un XML de ejemplo y se marcan los nodos a quitar; al guardar, el servicio (ya instalado) empieza a vigilar la carpeta y procesa solo las dos facturas que llegan. Datos inventados.

![Demo de la versión con IA](docs/demo.gif)

Descarga: [QuitaNodos3000-v2.0.0.zip](https://github.com/Gurizzo/Quita-nodos-3000/releases/download/v2.0.0/QuitaNodos3000-v2.0.0.zip) (Release [v2.0.0](https://github.com/Gurizzo/Quita-nodos-3000/releases/tag/v2.0.0)). Se descomprime y se abre `QuitaNodos3000.exe`; no hace falta instalar .NET.

## Qué hace
- **Perfiles**: varios a la vez, cada uno con nombre, carpeta de entrada, carpeta de salida, nodos a quitar, activo sí/no y cuándo procesar.
- **Servicio de Windows** (uno solo para todos los perfiles):
  - *Apenas llega un archivo* (lo recomendado): usa `FileSystemWatcher`, espera a que el archivo termine de escribirse y reintenta si otro programa lo tiene bloqueado.
  - *Cada N minutos*: revisa la carpeta cada tanto, por si en esa carpeta los avisos de Windows no son confiables (por ejemplo, algunas carpetas de red).
  - Al arrancar procesa lo que llegó mientras estaba apagado, y recarga la configuración sola cuando se guarda un cambio en la app.
  - Se instala, desinstala, inicia y detiene desde la app (Windows pide permiso con UAC).
- **Elegir nodos desde un XML de ejemplo**: muestra el árbol de nodos y atributos, con cuántas veces aparece cada uno y un valor de muestra; cada casilla marcada se guarda como XPath en el perfil. También se puede escribir un XPath a mano.
- **Procesar ahora**: procesa la carpeta de un perfil en el momento, como hacía la versión 1.
- **Registro de actividad**: qué archivo se procesó, cuántos nodos se quitaron y los errores, visible en la app.
- **Migración**: si junto al `.exe` está el `configuracion.xml` de la versión 1, se convierte en un primer perfil (desactivado, para revisarlo).
- **Aviso de versión nueva** (en las versiones posteriores a la 2.0.0): si hay un Release más nuevo, la ventana muestra un aviso con **Descargar** (abre la página del Release en el navegador) y **Ahora no** (no vuelve a avisar de esa versión). Nunca descarga ni instala nada sola.

- **Acerca de** (abajo a la izquierda): versión, autor, enlaces al portfolio y al repo, y los créditos de lo que es de terceros.

## Privacidad
- Los XML, las carpetas y los perfiles no salen de la PC.
- Lo único que la app consulta por Internet es `https://api.github.com/repos/Gurizzo/Quita-nodos-3000/releases/latest`, al abrir la ventana y como mucho una vez por día, para saber si hay una versión nueva. Es un pedido público, sin cuentas ni claves, que no manda datos de la persona, de la PC ni de los archivos: solo se identifica como `QuitaNodos3000`. Como en cualquier conexión, GitHub ve la dirección IP.
- Sin conexión o con un error no pasa nada: la app sigue igual. El servicio de Windows no consulta nada.

## Temas que trabaja
- **Servicio de Windows con .NET** (Worker Service y `UseWindowsService`): un `BackgroundService` que arranca un vigilante por perfil activo y los recarga cuando cambia `perfiles.json` (`src/QuitaNodos3000.Servicio`, `CoordinadorDePerfiles.cs`).
- **`FileSystemWatcher` robusto**: espera a que el archivo deje de cambiar, prueba abrirlo en modo exclusivo antes de leerlo, recrea el vigilante si se desborda el búfer y hace barridos de seguridad (`VigilanteDePerfil.cs`, `EsperaDeArchivo.cs`).
- **XML y XPath**: `SelectNodes` para quitar elementos y atributos, carga segura sin DTD ni entidades externas, y escritura a un temporal que después se renombra para no dejar archivos a medias (`QuitadorDeNodos.cs`).
- **Árbol de un XML**: junta los elementos repetidos por camino y genera el XPath de cada uno, con `local-name()` cuando hay espacios de nombres (`ArbolXml.cs`).
- **WPF moderno con [WPF-UI](https://github.com/lepoco/wpfui)**: ventana Fluent (Mica, tema claro u oscuro según Windows), tarjetas, `TreeView` con casillas, enlaces de datos con `INotifyPropertyChanged` (`src/QuitaNodos3000.App`).
- **Permisos de Windows**: la app corre como usuario común y se vuelve a abrir con UAC solo para instalar o controlar el servicio con `sc.exe` y `ServiceController`; da permisos a la carpeta de datos compartida (`ServicioWindows.cs`).
- **Configuración compartida en JSON** con `System.Text.Json` en `%ProgramData%`, con escritura atómica (`AlmacenConfiguracion.cs`).
- **Consulta HTTP acotada**: `HttpClient` con tiempo y tamaño máximos, validación estricta de la respuesta y enlace armado por la app, sin usar el que viene de la red (`Actualizaciones.cs`).
- **Pruebas unitarias con MSTest** y **CI con GitHub Actions** (compilación y pruebas en cada push y PR).

## Stack
- C# y [.NET](https://github.com/dotnet/runtime) 10 (MIT, Microsoft y .NET Foundation): app WPF (`net10.0-windows`), servicio Worker (`net10.0-windows`) y librería compartida (`net10.0`).
- [WPF-UI](https://github.com/lepoco/wpfui) 4.3 (MIT, Leszek Pomianowski y colaboradores) para el diseño. Trae los íconos [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) (MIT, Microsoft).
- `Microsoft.Extensions.Hosting.WindowsServices` y `System.ServiceProcess.ServiceController` (MIT, de Microsoft).
- MSTest 4 para las pruebas (no va dentro de la app).
- El ícono de la app es propio (`assets/icono.svg`).
- Los avisos de licencia de terceros van en [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt), que también se copia al `.zip` del Release.

## Estructura
```
QuitaNodos3000.slnx
src/
  QuitaNodos3000.Nucleo/      lógica compartida
    QuitadorDeNodos.cs        quita los nodos de un XML y guarda el resultado
    ProcesadorDePerfil.cs     procesa la carpeta de un perfil (todo o solo lo pendiente)
    VigilanteDePerfil.cs      vigila una carpeta (al llegar un archivo o cada N minutos)
    CoordinadorDePerfiles.cs  un vigilante por perfil activo; recarga al cambiar la configuración
    ArbolXml.cs               árbol de nodos de un XML de ejemplo, con el XPath de cada uno
    Actualizaciones.cs        aviso de versión nueva (solo lo usa la ventana)
    Perfil.cs, AlmacenConfiguracion.cs, RutasApp.cs, Registro.cs, MigradorConfiguracionVieja.cs
  QuitaNodos3000.Servicio/    el servicio de Windows
  QuitaNodos3000.App/         la app WPF (MainWindow, ServicioWindows, Vistas)
tests/
  QuitaNodos3000.Pruebas/     pruebas unitarias (MSTest)
assets/                       ícono (icono.svg, icono.ico, icono.png y el script que los genera)
publicar.ps1                  publica la app y el servicio juntos en dist\
```

Datos en `C:\ProgramData\QuitaNodos3000\`: `perfiles.json` (la configuración) y `registro\actividad.log` (rota al pasar de 2 MB). Aparte, `%LOCALAPPDATA%\QuitaNodos3000\actualizaciones.json` guarda, por usuario, la fecha de la última consulta de versión y la versión a la que se le dijo «Ahora no».

## Compilar y probar
Necesita Windows y el SDK de .NET 10.

```
dotnet build QuitaNodos3000.slnx -c Release
dotnet test QuitaNodos3000.slnx -c Release
```

Para usarla hay que publicar la app y el servicio juntos (la app busca el servicio en la subcarpeta `servicio`):

```
.\publicar.ps1                      # dist\, necesita el runtime de escritorio de .NET 10
.\publicar.ps1 -Autocontenido -Zip  # dist\ con .NET incluido, más el .zip del Release
```

## Cómo se usa
1. Abrir `QuitaNodos3000.exe` y apretar **Nuevo** para crear un perfil.
2. Ponerle nombre y elegir la carpeta de **entrada** (donde llegan los XML) y la de **salida** (donde quedan sin los nodos, con el mismo nombre).
3. Elegir los nodos a quitar: **Cargar XML de ejemplo…** y marcar casillas, o escribir un XPath y **Agregar**.
4. Elegir cuándo procesar: **apenas llega un archivo** o **cada N minutos**.
5. **Guardar**. Con **Procesar ahora** se procesa la carpeta en el momento, sin el servicio.
6. Para que se procese solo, **Instalar** el servicio (Windows pide permiso). Queda en marcha y arranca con Windows; se puede detener o desinstalar desde la misma app.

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

queda así en la carpeta de salida:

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

## Limitaciones
- Solo lee los `.xml` de la carpeta de entrada, no los de sus subcarpetas.
- El archivo de salida se llama igual que el de entrada y, si ya existe, se reemplaza. (La versión 1 usaba un nombre GUID; ahora se conserva el nombre para saber qué archivos ya se procesaron.)
- El elemento raíz no se puede quitar: el resultado dejaría de ser un XML.
- El servicio corre como LocalSystem: puede leer cualquier carpeta local, pero las carpetas de red que piden usuario pueden no ser accesibles.
- En los barridos, un archivo reemplazado por otro con fecha de modificación anterior a su resultado no se vuelve a procesar; en el modo «apenas llega un archivo» sí se procesa al llegar.

## Código original (sin IA)
El código tal como lo escribí en 2022, sin ayuda de IA, está en la rama [`codigo-sin-ia-legacy`](https://github.com/Gurizzo/Quita-nodos-3000/tree/codigo-sin-ia-legacy).

Desde el 10/12/2026, con ayuda de IA: primero se cambió el ícono de terceros por uno propio, se arregló la compilación y se documentó el repo (v1.0.0, misma ventana de 2022). Después se rehízo como versión 2.0 en .NET 10: diseño nuevo con WPF-UI, perfiles, servicio de Windows, selector de nodos desde un XML de ejemplo, pruebas unitarias y CI.
