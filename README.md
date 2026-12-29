# Robocopy GUI

Interfaz gráfica nativa, ligera y segura para **Robocopy** en Windows. Compilada como ejecutable independiente (`RobocopyGUI.exe`) sin dependencias externas adicionales (usa .NET Framework 4.x incluido en Windows).

## Características principales

- **Sencilla de usar**: selecciona **Origen** y **Destino** (con selector moderno de Windows o arrastrando carpetas), elige un **Modo rápido** y pulsa **Iniciar Copia**.
- **Segura por diseño**:
  - **Simulación en 1 clic (`🔍 Simular /L`)**: comprueba exactamente qué archivos se copiarían o eliminarían sin tocar ningún dato.
  - **Reintentos seguros predeterminados (`/R:3 /W:5`)**: evita el bloqueo clásico de Robocopy (1 millón de reintentos × 30 s).
  - **Validaciones previas**: impide copiar una carpeta dentro de sí misma (recursión infinita), borrar el origen accidentalmente con `/MIR` o `/PURGE`, y detecta incompatibilidades oficiales (`/MT` con `/IPG`, `/EFSRAW`, `/LFSM`).
  - **Diálogo de confirmación** obligatorio para opciones destructivas (`/MIR`, `/PURGE`, `/MOV`, `/MOVE`, `/M`, `/CREATE`, `/REG`).
  - **Escapado seguro de rutas** (incluyendo raíces de disco como `C:\` y rutas con espacios).
- **Control total del proceso**:
  - **▶ Iniciar Copia** y **🔍 Simular (`/L`)**
  - **⏸ Pausar** y **▶ Reanudar** (suspende y reanuda todos los hilos del proceso `robocopy.exe` de forma limpia)
  - **⏹ Interrumpir** (detiene de forma segura incluso si está pausado; al volver a iniciar, Robocopy omite los archivos ya copiados)
  - **Consola en tiempo real con colores**, barra de progreso, contador de archivos/errores y decodificación en español de los códigos de salida (`0`–`16`).
- **Todas las opciones de Robocopy** organizadas en 4 pestañas con explicaciones en español al pasar el ratón:
  1. **Copia y Rendimiento** (`/S`, `/E`, `/LEV`, `/MT`, `/J`, `/Z`, `/B`, `/ZB`, `/EFSRAW`, `/NOOFFLOAD`, `/COMPRESS`, `/SPARSE`, `/NOCLONE`, `/COPY`, `/SEC`, `/COPYALL`, `/NOCOPY`, `/SECFIX`, `/TIMFIX`, `/DCOPY`, `/NODCOPY`, `/PURGE`, `/MIR`, `/MOV`, `/MOVE`, `/SJ`, `/SL`, `/CREATE`, `/FAT`, `/256`, `/A+:`, `/A-:`)
  2. **Selección y Filtros** (`/XF`, `/XD`, `/A`, `/M`, `/IA:`, `/XA:`, `/XC`, `/XN`, `/XO`, `/XX`, `/XL`, `/IS`, `/IT`, `/IM`, `/MAX`, `/MIN`, `/MAXAGE`, `/MINAGE`, `/MAXLAD`, `/MINLAD`, `/FFT`, `/DST`, `/XJ`, `/XJD`, `/XJF`)
  3. **Reintentos, Límites y Horario** (`/R`, `/W`, `/REG`, `/TBD`, `/LFSM`, `/IPG`, `/IoMaxSize`, `/IoRate`, `/Threshold`, `/MON`, `/MOT`, `/RH`, `/PF`)
  4. **Registro y Trabajos** (`/L`, `/X`, `/V`, `/TS`, `/FP`, `/BYTES`, `/NS`, `/NC`, `/NFL`, `/NDL`, `/NP`, `/ETA`, `/NJH`, `/NJS`, `/UNICODE`, `/LOG`, `/LOG+`, `/UNILOG`, `/UNILOG+`, `/TEE`, `/JOB`, `/SAVE`, `/QUIT`, `/NOSD`, `/NODD`, `/IF`)
- **Guardar y cargar perfiles** en `.xml`, copiar el comando exacto al portapapeles y exportar el log de consola.

## Cómo recompilar (opcional)

Ejecuta en PowerShell:

```powershell
.\build.ps1
```
