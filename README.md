XBOX LED CONTROL — PROTOTIPO EXPERIMENTAL
=========================================

Objetivo
--------
Intentar apagar/encender el LED del botón Xbox Series X|S desde Windows 10 x64
sin desconectar el mando ni reemplazar el controlador de Microsoft.

IMPORTANTE
----------
Este proyecto es un prototipo de código fuente. No se ha podido probar con tu
mando ni con tu adaptador inalámbrico porque no está conectado durante el
desarrollo. La documentación pública de xbledctl describe expresamente el
funcionamiento por USB; no garantiza el adaptador inalámbrico oficial.

La app usa la interfaz privada/no documentada \.\XboxGIP y un IOCTL observado
mediante ingeniería inversa. Microsoft puede cambiarla en futuras versiones.
No instala drivers, no modifica xboxgip.sys y no necesita ejecutar como admin.

Compilar en Windows 10 x64
--------------------------
1. Ya tienes .NET SDK 6.0.202; este proyecto está configurado para net6.0-windows.
2. Abre PowerShell en esta carpeta.
3. Ejecuta:

   dotnet build -c Release

4. Para generar un EXE autocontenido (sin instalar el runtime .NET en el PC destino), ejecuta:\n\n   dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true\n\n   El EXE se genera en bin\\Release\\net6.0-windows\\win-x64\\publish\\XboxLEDControl.exe\n\n5. Ejecuta:

   .\bin\Release\net6.0-windows\XboxLEDControl.exe

Uso
---
1. Enciende y sincroniza el mando con el adaptador inalámbrico oficial.
2. Cierra temporalmente Xbox Accessories si está abierto.
3. Abre XboxLEDControl.
4. Pulsa "Apagar LED".
5. Comprueba que el mando sigue respondiendo en un juego o en joy.cpl.

Si aparece un error de tiempo agotado o no llega ningún anuncio GIP, no se ha
cambiado nada. En ese caso necesitaremos el diagnóstico con el mando conectado
para adaptar la detección al adaptador inalámbrico.

El ajuste es temporal: al apagar/reconectar el mando puede volver el brillo
predeterminado. El inicio automático/residente no está implementado aún.

Referencias técnicas:
- https://github.com/Leclowndu93150/xbledctl
- docs/RESEARCH.md del repositorio anterior
