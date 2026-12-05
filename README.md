# MediRed

Prototipo académico en español para Tecsup. Historial médico con permisos por registro, roles **Paciente / Doctor**, sesiones reales por cookies y actividad de consultas. **Todos los nombres, establecimientos, cuentas y resultados son ficticios.**

ASP.NET Core 10 · Razor Pages · EF Core 10 · SQLite. Interfaz y recursos locales, sin CDN ni servicios externos durante la demo.

Repositorio privado: [Naldo-developer/medired-demo](https://github.com/Naldo-developer/medired-demo).

## Requisitos y arranque en Windows

SDK de .NET 10. Internet solo para descargar paquetes la primera vez. Node.js 22.13 o posterior únicamente para las pruebas automatizadas.

Desde la carpeta del proyecto en PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Iniciar.ps1
```

Abre **http://localhost:5180**. El script compila y deja el servidor en segundo plano. Aplica las migraciones y carga la demo solo si la base está vacía. Los logs y el PID están en `.runtime/`.

Alternativa en primer plano: `dotnet run --launch-profile MediRed`; se detiene con `Ctrl+C`.

## Cuentas de demostración

En el login local hay dos botones que crean sesiones reales:

| Persona | Rol | Correo |
| --- | --- | --- |
| Lucía Torres | Paciente | lucia@medired.demo |
| Dra. Camila Flores | Doctor · Medicina interna | camila@medired.demo |

Acceso opcional por correo: contraseña ficticia **`MediRed2026!`** para ambas cuentas. También existen Mateo Rivas, Valeria Mendoza, Diego Salazar, Dr. Andrés Vega (Cardiología) y Dra. Elena Ruiz (Medicina familiar).

Usa un navegador normal para Lucía y otro navegador o incógnito para Camila; dos ventanas normales del mismo perfil comparten cookies.

## Detener, reiniciar y restaurar

```powershell
# Detener el servidor iniciado con el script
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Detener.ps1

# Volver a iniciar conservando permisos y actividad
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Iniciar.ps1

# Restauración voluntaria: borra cambios de la demo y vuelve a dejarla activa
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Restaurar-Demo.ps1
```

La restauración devuelve los tres registros de Lucía a privados, elimina la actividad y mantiene un examen de Mateo autorizado para Camila. No hay un botón web de reinicio. Comando interno equivalente, con el servidor detenido: `dotnet run --no-launch-profile -- --reset-demo`.

La base y las claves de sesión quedan en `App_Data/`, excluido de Git. **No elimines esa carpeta para reiniciar.**

## Verificación y demo

```powershell
# Ejecuta el recorrido, reinicia dos veces y restaura el escenario al finalizar
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probar.ps1
```

Resultado y límites: [pruebas verificadas](docs/PRUEBAS.md). Recorrido sugerido: [guion de tres minutos](docs/DEMO.md).

Las consultas se filtran por propietario o permiso activo en el servidor. Compartir y revocar requieren rol Paciente y propiedad del registro. Un índice único evita permisos duplicados. Las escrituras llevan protección CSRF; las lecturas autorizadas del Doctor quedan registradas en UTC y se muestran en hora de Lima. Las respuestas clínicas indican `no-store`; revocar impide nuevas consultas incluso con una URL guardada.

## GitHub privado

Se necesita una sesión autenticada de GitHub CLI. En este equipo se descargó una copia oficial local, excluida de Git:

```powershell
.\.tools\github\bin\gh.exe auth login --hostname github.com --git-protocol https --web
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Publicar-GitHub.ps1
```

En otro equipo instala GitHub CLI con `winget install --id GitHub.cli --exact`, ejecuta `gh auth login --hostname github.com --git-protocol https --web` y luego el script de publicación. El script crea un repositorio **privado** nuevo `medired-demo`, o `medired-demo-2`, etc. si ya existe; se detiene si el checkout ya tiene `origin`, para no modificar repositorios anteriores. Nunca guardes tokens en el proyecto.
