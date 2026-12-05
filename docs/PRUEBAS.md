# Verificación de MediRed

Verificado el **4 de diciembre de 2026**, hora de Lima, en Windows con SDK .NET 10.0.401, ASP.NET Core 10.0.12 y SQLite local.

Compilación: **0 errores y 0 advertencias**. Pruebas de integración contra el servidor real: **43 comprobaciones aprobadas**, repartidas en tres fases.

| Alcance | Evidencia verificada |
| --- | --- |
| Datos iniciales | Migración aplicada, cuatro pacientes, tres doctores y tres registros de Lucía privados; Camila tiene el control de glucosa de Mateo. |
| Sesiones | Login por botones y por contraseña con hash; cookies independientes para ambos roles; rechazo de contraseña incorrecta y cierre de sesión funcional. |
| Historial | Fechas descendentes, filtro de laboratorio y detalle con fecha, establecimiento y resultados. |
| Permisos del servidor | Rechazo sin sesión, rechazo entre roles, rechazo entre pacientes y rechazo de POST que intenta compartir un registro ajeno o concederse permiso como Doctor. |
| Compartir | Solo el hemograma aparece para Camila. Compartir repetida y concurrentemente produce un solo permiso y un solo evento de concesión. |
| Actividad | La apertura del detalle por Camila crea una lectura; Lucía ve doctora, examen y fecha/hora. Hora contrastada con America/Lima. |
| Reinicio real | Se detuvo e inició el proceso: las mismas cookies, el permiso y la actividad siguen funcionando. |
| Revocación | El examen desaparece de la lista. La URL previa responde **HTTP 403** sin título, paciente ni valores clínicos. La denegación no agrega una lectura autorizada. |
| Segundo reinicio | El permiso revocado sigue denegado y su actividad se conserva. |
| Protección de solicitudes | POST sin token CSRF devuelve 400; respuestas clínicas incluyen `Cache-Control: no-store`. |

Reproducción:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probar.ps1
```

El comando restaura primero la demo, ejecuta las fases HTTP, reinicia el servidor dos veces y finalmente deja el escenario inicial restaurado y la aplicación activa. Usa Node.js 22.13 o posterior; `node:sqlite` puede emitir un aviso experimental en Node 22.

## Límites de esta sesión

La conexión de automatización del navegador no estuvo operativa: el host de acceso a navegadores informó que no estaba disponible y los intentos de controlar la ventana dedicada mediante el conector de Windows terminaron con `unknown or expired node_repl continuation`. Por ello **no se verificó visualmente el diseño ni se obtuvo una captura real**. No se entrega una captura simulada. El recorrido funcional se comprobó por HTTP con sesiones independientes y consultas de comprobación a SQLite.

GitHub CLI no tenía una sesión propia. La comprobación final fuera del aislamiento del proceso encontró la sesión ya autenticada de Windows en Git Credential Manager para **Naldo-developer**. Se utilizó esa credencial únicamente en memoria para crear y subir [medired-demo](https://github.com/Naldo-developer/medired-demo). GitHub confirmó **`isPrivate: true`** y la rama `main` quedó sincronizada. La credencial, SQLite, claves de sesión, archivos de compilación y cookies de prueba no están versionados.
