# Quita-nodos-3000

App de escritorio para Windows (repo público, original de 2022, rehecha como v2.0 en 12/2026) que quita nodos de XML con XPath. Perfiles (carpeta de entrada, carpeta de salida, XPath, activo, modo), un servicio de Windows que vigila las carpetas de los perfiles activos, y una app WPF para configurarlos y elegir nodos desde un XML de ejemplo. Los originales no se tocan; el resultado conserva el nombre del archivo.

## Compilar, probar y correr
- Windows y SDK de .NET 10.
- `dotnet build QuitaNodos3000.slnx -c Release` y `dotnet test QuitaNodos3000.slnx -c Release` (MSTest, ~70 pruebas, unos segundos).
- `.\publicar.ps1` publica la app en `dist\` y el servicio en `dist\servicio\` (la app busca el servicio ahí; desde `bin\` el botón Instalar queda deshabilitado). `-Autocontenido -Zip` arma el `.zip` del Release.
- CI: `.github/workflows/ci.yml` (build + test en `windows-latest`).
- `QUITANODOS_DATOS=<carpeta>` hace que la app y el servicio usen otra carpeta de datos en vez de `C:\ProgramData\QuitaNodos3000` (útil para probar la app sin tocar la configuración real; el servicio instalado no ve esa variable). Incluye `actualizaciones.json`.

## Probar en la PC
Con XML inventados (nada de datos reales) y carpetas de prueba fuera del repo:
1. Publicar, abrir `dist\QuitaNodos3000.exe`, crear dos perfiles (uno «al llegar un archivo», otro «cada 1 minuto»), cargar un XML de ejemplo y marcar nodos.
2. **Instalar** el servicio (pide UAC), soltar XML en las dos carpetas de entrada y ver que aparezcan en las de salida sin los nodos (el de minutos tarda hasta 1 min). La actividad se ve en la app y en `C:\ProgramData\QuitaNodos3000\registro\actividad.log`.
3. Probar Detener → soltar un archivo → Iniciar (lo procesa el barrido inicial) y cambiar un perfil con el servicio en marcha (se recarga solo).
4. Al terminar: **Desinstalar** el servicio, borrar `C:\ProgramData\QuitaNodos3000` y las carpetas de prueba.
- Aviso de versión nueva, sin instalar el servicio y con `QUITANODOS_DATOS` en una carpeta temporal: compilar con `-p:Version=1.9.0` simula que hay una versión nueva; la versión normal no tiene que avisar; con `HTTPS_PROXY=http://127.0.0.1:1` se simula estar sin conexión. Borrar `actualizaciones.json` entre pruebas (una consulta por día).
- Para un GIF sin rutas personales: una unión `mklink /J C:\Ejemplo <carpeta de prueba>` (una unidad `subst` no sirve: el servicio corre como LocalSystem y no la ve).

## Estructura
- `src/QuitaNodos3000.Nucleo` (net10.0): `QuitadorDeNodos` (quitar nodos, carga XML segura, escritura atómica), `ProcesadorDePerfil` (carpeta completa o solo pendientes), `VigilanteDePerfil` (FileSystemWatcher con espera/reintentos, o temporizador; barrido inicial), `CoordinadorDePerfiles` (un vigilante por perfil activo, recarga `perfiles.json` cada 2 s si cambió), `ArbolXml`, `Perfil`, `AlmacenConfiguracion` (JSON), `RutasApp`, `Registro` (archivo rotativo), `Actualizaciones` (aviso de versión nueva), `MigradorConfiguracionVieja`.
- `src/QuitaNodos3000.Servicio` (Worker, `UseWindowsService`, nombre `QuitaNodos3000`, LocalSystem). `--una-vez` procesa lo pendiente y sale.
- `src/QuitaNodos3000.App` (WPF + WPF-UI): `MainWindow`, `AcercaDe` (versión del ensamblado, autor, enlaces y créditos: tiene que coincidir con el «Stack» del README y con `THIRD-PARTY-NOTICES.txt`, que `publicar.ps1` copia al zip), `Vistas.cs` (PerfilVista, NodoVista), `ServicioWindows.cs` (instalar/controlar el servicio).
- `tests/QuitaNodos3000.Pruebas` (MSTest, sin paralelismo porque `RutasApp` es estático).
- `assets/`: `icono.svg` y `generar-icono.py`, que genera `icono.ico` e `icono.png`.

## Decisiones
- La rama `codigo-sin-ia-legacy` guarda el código original de 2022, hecho sin IA (commit 498f812). No se toca; el README la enlaza. El Release borrador `v1.0.0` es la ventana de 2022 con la compilación arreglada; la v2 salió como Release `v2.0.0` (11/12/2026), con el `.zip` autocontenido.
- Un solo servicio para todos los perfiles (no uno por carpeta). Modo principal «al llegar un archivo»; «cada N minutos» como respaldo.
- La app corre como usuario común (`asInvoker`) y se vuelve a abrir a sí misma con UAC (`--servicio <accion> --resultado <archivo>`) solo para instalar/desinstalar/iniciar/detener. Al instalar da permiso de modificación a Usuarios autenticados sobre `C:\ProgramData\QuitaNodos3000`, para que app y servicio escriban la configuración y el registro.
- El resultado conserva el nombre de entrada (la v1 usaba GUID): así el barrido sabe qué está pendiente (no hay resultado o la entrada es más nueva).
- Un perfil activo tiene que ser válido para guardarse; uno desactivado puede quedar a medias. La configuración migrada de la v1 entra desactivada.
- Aviso de versión nueva: solo la ventana consulta el último Release (`releases/latest`), como mucho una vez por día, sin mandar datos; el servicio no consulta nada. La fecha se anota antes de consultar (un intento fallido cuenta). El enlace se arma con la etiqueta validada, nunca con el `html_url` de la respuesta. El estado va en `%LOCALAPPDATA%\QuitaNodos3000\actualizaciones.json` porque es de cada usuario. Las etiquetas de Release tienen que ser `vX.Y.Z`; cualquier otra (`sin-ia`, `-beta`) se ignora, y `sin-ia` no puede quedar marcada como «Latest» porque taparía el aviso.
- Diseño con WPF-UI (MIT), tema y acento según Windows. Liberador-OneDrive (mismo autor) sirvió de referencia para el servicio, pero usa un tema propio.
- `publicar.ps1` se guarda en UTF-8 con BOM para que Windows PowerShell 5.1 lea bien los acentos.

## Pendientes
- Elegir la cuenta del servicio (hoy LocalSystem) para carpetas de red con usuario.
- Subcarpetas de entrada (hoy solo el primer nivel).
