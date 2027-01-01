
<p align="center">
  <img src="Installer/Msix/Assets/Square44x44Logo.targetsize-256_altform-unplated.png" width="128" alt="Logotipo de OpenNetMeter"/>
</p>

<h1 align="center">OpenNetMeter™</h1>

<p align="center">
  <a href="README.md"><img src="https://img.shields.io/badge/English-64748b?style=flat-square" height="26" alt="English"/></a>
  <a href="README.zh-Hans.md"><img src="https://img.shields.io/badge/%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-64748b?style=flat-square" height="26" alt="简体中文"/></a>
  <img src="https://img.shields.io/badge/Espa%C3%B1ol-0f766e?style=flat-square" height="26" alt="Español"/>
  <a href="README.de.md"><img src="https://img.shields.io/badge/Deutsch-64748b?style=flat-square" height="26" alt="Deutsch"/></a>
</p>

Un programa sencillo para supervisar su uso de red y de datos. Hecho para el usuario medio de Windows.
https://opennetmeter.com

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/es%20dark.svg" width="200" alt="Consíguelo en Microsoft"/></a>

[![Buy me a coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-support%20OpenNetMeter-FFDD00?logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/ashfaaq18)

> Esta es una traducción. Si hay diferencias, prevalece el [README en inglés](README.md).

## Descripción

El programa ofrece las siguientes funciones:

- Velocidad de la red.
- Consumo de datos de la sesión de la conexión actual.
- Consumo de datos de hoy.
- Consumo de datos detallado para cualquier intervalo de fechas dentro del periodo de historial que elija (60 días de forma predeterminada, hasta para siempre), exportable como CSV, JSON o un informe HTML.
- Grabar el consumo de datos por aplicación entre Grabar y Detener (por ejemplo, la descarga de un juego o una videollamada) y exportar el resultado.
- Sigue el adaptador de red que Windows usa realmente para el tráfico de internet, de modo que las VPN de túnel completo (WireGuard, etc.) también se cuentan por aplicación. También puede fijar un adaptador concreto.
- Fijar un límite de datos diario o mensual para una red y recibir una notificación al alcanzarlo, con un aviso previo opcional.
- Un miniwidget que muestra la velocidad de la red y su consumo de la sesión o desde la fecha que elija. Puede colocarse dentro de la barra de tareas (en cualquier borde de la pantalla, también con la barra de tareas vertical) o flotar en cualquier lugar como una ventana pequeña, y se aparta de las aplicaciones a pantalla completa.
- Disponible en inglés, chino simplificado, español y alemán. ¿Quiere otro idioma o ha encontrado un error? Consulte [cómo traducir](OpenNetMeter/Localization/README.md) (en inglés).

## Instalación

### Microsoft Store (recomendado)

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/es%20dark.svg" width="200" alt="Consíguelo en Microsoft"/></a>

La versión de la Store está firmada por Microsoft, así que se instala sin advertencias de seguridad (incluso con Smart App Control activado) y se actualiza automáticamente.

También puede instalarla con winget:

```
winget install --id 9NT6DDJJ8D4W --source msstore
```

### Instalador MSI

> Este instalador puede provocar una advertencia de seguridad de Windows porque no tiene firma de código. No es una señal de malware. Actualmente no tengo un certificado de firma de código, y esos certificados cuestan dinero. Si lo descargó de la página oficial de versiones de OpenNetMeter en GitHub, puede continuar con tranquilidad. Si Smart App Control está activado, Windows impide que se inicie la aplicación sin firmar; use en su lugar la versión de Microsoft Store.

1. Descargue el .msi más reciente de la [página de versiones](https://github.com/Ashfaaq18/OpenNetMeter/releases) y ejecútelo. En un PC con Windows on Arm, elija el que lleva `arm64` en el nombre.

> Ya no hace falta el formato .zip ni instalar por separado el entorno de ejecución de .NET :)

### Después de instalar

1. La aplicación necesita privilegios de administrador, por lo que Windows pide permiso al iniciarla.
2. Opcional: para que se inicie con Windows, vaya a la pestaña Configuración y active «Iniciar con Windows».
3. Instale la versión de la Store o el MSI, no los dos. Si cambia a la versión de la Store, desinstale antes el MSI.

## Desinstalación

1. Desinstálela desde el Panel de control o desde Configuración > Aplicaciones > Aplicaciones instaladas.
(En las versiones 0.12.1 y anteriores, basta con eliminar la carpeta.)

## Uso/Ejemplos

Consulte https://opennetmeter.com/features para ver un recorrido completo por el producto

## Apoyo

OpenNetMeter es gratuito y obra de una sola persona. Si le resulta útil, puede apoyarlo en https://buymeacoffee.com/ashfaaq18 ☕

## Licencia y marca

El código fuente está bajo la [Apache License 2.0](LICENSE). El nombre y el logotipo de OpenNetMeter son marcas del responsable del proyecto y no están cubiertos por esa licencia. Si crea una bifurcación del proyecto, consulte la [política de marcas](TRADEMARKS.md) (en inglés).
