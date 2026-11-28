# Xbox LED Control

Prototipo experimental para apagar o encender el LED del botón Xbox de un mando Xbox Series X|S desde Windows 10/11 x64, sin desconectar el mando ni reemplazar el controlador de Microsoft.

![Interfaz de Xbox LED Control](docs/interfaz.png)

## Aviso importante

Este proyecto es un prototipo de código fuente. No se ha probado con un mando ni con un adaptador inalámbrico reales. La documentación pública de [xbledctl](https://github.com/Leclowndu93150/xbledctl) describe el funcionamiento por USB y no garantiza el adaptador inalámbrico oficial.

La aplicación usa la interfaz privada y no documentada `\\.\XboxGIP` y un IOCTL obtenido por ingeniería inversa, así que Microsoft puede cambiarla en futuras versiones. No instala controladores, no modifica `xboxgip.sys` y no necesita ejecutarse como administrador.

## Qué hace

- **Buscar mandos** consulta al controlador GIP qué mandos están conectados y los muestra en la lista (`Xbox Wireless Controller (1)`, `(2)`…).
- **Apagar LED** y **Encender LED** envían la orden al mando seleccionado en la lista.
- La barra inferior indica el resultado: información, buscando, correcto, aviso o error.

El ajuste es temporal: al apagar o reconectar el mando puede volver el brillo predeterminado. El inicio automático o residente no está implementado.

## Requisitos

- Windows 10 u 11 de 64 bits.
- [.NET SDK 6.0](https://dotnet.microsoft.com/download/dotnet/6.0) o superior. El proyecto apunta a `net6.0-windows`.
- Un mando Xbox sincronizado, por USB o con el adaptador inalámbrico oficial.

## Compilar

Desde PowerShell, en la carpeta del proyecto (la que contiene `XboxLEDControl.csproj`):

```powershell
dotnet build -c Release
.\bin\Release\net6.0-windows\XboxLEDControl.exe
```

Para generar un único `.exe` que funcione sin tener .NET instalado:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

El resultado queda en `bin\Release\net6.0-windows\win-x64\publish\XboxLEDControl.exe`.

## Uso

1. Enciende y sincroniza el mando.
2. Cierra temporalmente Xbox Accessories si está abierto.
3. Abre XboxLEDControl y pulsa **Buscar mandos** si la lista está vacía.
4. Elige el mando en la lista.
5. Pulsa **Apagar LED** o **Encender LED**.
6. Comprueba que el mando sigue respondiendo en un juego o en `joy.cpl`.

Si aparece un error de tiempo agotado o no llega ningún anuncio GIP, no se ha cambiado nada. En ese caso hace falta un diagnóstico con el mando conectado para adaptar la detección al adaptador inalámbrico.

## Estructura

| Archivo | Contenido |
| --- | --- |
| `Program.cs` | Punto de entrada. |
| `MainForm.cs` | Ventana principal y lógica de la interfaz. |
| `Controls.cs` | Controles propios: cabecera, panel, botones, lista y barra de estado. |
| `Theme.cs` | Colores, tipografías, escala global de la interfaz y carga de recursos. |
| `Icons.cs` | Iconos dibujados con GDI+ y logotipo Xbox. |
| `GipLed.cs` | Comunicación con `\\.\XboxGIP`: enumerar mandos y enviar la orden de LED. |
| `header_controller.png`, `xbox_logo.png` | Imágenes de la cabecera, incrustadas en el ejecutable. |
| `docs/interfaz.png` | Imagen de la interfaz usada en este README. |

El tamaño de la ventana se ajusta con `Theme.UiScale` en `Theme.cs` (1.0 es 768×470 px; el valor actual es 0.85).

## Referencias técnicas

- [xbledctl](https://github.com/Leclowndu93150/xbledctl)
- `docs/RESEARCH.md` del repositorio anterior
