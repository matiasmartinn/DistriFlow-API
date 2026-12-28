# Commits atómicos

1. Identificar los repositorios y ramas de la tarea. Revisar `git status --short --branch`, `git diff`, `git diff --cached` y los archivos nuevos relevantes. Si la tarea incluye ambos repositorios, revisarlos por separado.
2. Agrupar por cambio funcional verificable. Incluir las pruebas y migraciones correspondientes en el mismo commit. Separar correcciones independientes. Si se pidió commitear durante la implementación, cerrar un commit por bloque funcional terminado.
3. Seleccionar archivos o hunks explícitamente y preservar los cambios y el staging ajenos a la tarea. Si no se puede aislar un grupo con seguridad, dejarlo pendiente e indicar el motivo.
4. Revisar el contenido exacto de cada commit antes de crearlo y ejecutar `git diff --cached --check` cuando se use el índice. Seguir el estilo del historial reciente, normalmente `tipo(área): resumen`, por ejemplo `fix(validation): reject invalid date ranges`.
5. Crear los commits cuando la tarea lo autorice. Verificar el estado final de cada repo e informar rama, hashes, validaciones ejecutadas y cambios pendientes. Ejecutar push, PR o merge cuando formen parte de la tarea.
