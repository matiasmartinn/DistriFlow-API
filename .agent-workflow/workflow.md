# Flujo compartido

Consultar primero [.agent-workflow/project.md](project.md) y las reglas del repositorio. Ante diferencias, priorizar las decisiones locales aplicables.

## Antes de trabajar

- Identificar qué repositorios afecta la tarea y leer el `AGENTS.md` de cada uno. Consultar la documentación específica que indique y sea relevante para el cambio.
- Antes de editar o cambiar de rama, comprobar la rama y el estado de Git en los repositorios afectados. Preservar los cambios locales existentes.
- Identificar los repositorios y worktrees reales con Git; no deducir su función por el nombre de la carpeta. Usar archivos y comandos del checkout activo.
- Leer primero el código afectado y una implementación similar; ampliar la búsqueda solo si quedan dependencias o dudas concretas. No releer documentación ya revisada que no cambió.

## Reglas globales

- El código actual describe lo implementado; el pedido y los criterios acordados definen lo esperado. No convertir un bug existente en una regla ni ajustar documentación para justificarlo.
- Hacer el mínimo cambio necesario, sin refactors ni cambios ajenos a la tarea.
- No introducir nuevas librerías, capas o patrones sin necesidad.
- Para cambios de integración, verificar endpoint, request, response y permisos. Validar el comportamiento con API y WEB juntos.
- Ejecutar las validaciones definidas por cada proyecto antes de terminar.
- Resolver decisiones rutinarias con los patrones existentes. Consultar solo cuando falte una decisión de producto, alcance o compatibilidad que cambie el resultado.

## Coordinación de agentes

- Un agente es responsable del resultado de cada tarea. Si se delega, indicar objetivo, repositorio, alcance, dependencias y validación esperada. Compartir las decisiones ya tomadas y las rutas relevantes.
- Si API y WEB se implementan por separado, acordar el contrato antes de repartir el trabajo. El responsable valida el flujo completo.
- Para tareas simultáneas de escritura en ramas distintas del mismo repositorio, usar un worktree por rama. El responsable integra los resultados y revisa el diff final.
- Delegar solo trabajo independiente o una revisión con objetivo concreto; evitar que varios agentes investiguen lo mismo o editen los mismos archivos.
- Para cambios de comportamiento, reglas sensibles, CI, infraestructura, permisos, configuración operativa o scripts que escriban datos, pedir una revisión independiente al terminar cada entrega funcional, con el modelo indicado en Clasificación y revisión. En permisos, migraciones, concurrencia o contratos, incluir expresamente esos riesgos. Registrar en el PR los hallazgos confirmados y los descartados.

## Clasificación y revisión

Antes de implementar, el responsable clasifica cada entrega según el código afectado y los criterios de aceptación. Registrar una línea en el issue, plan o contexto de la tarea: `Complejidad: ... | Riesgo: ... | Revisor: modelo/esfuerzo | Motivo: ...`. No crear un documento aparte ni pedir confirmación para esta elección.

- **Complejidad baja:** cambio localizado, patrón conocido y resultado fácil de verificar. **Media:** varias piezas con contratos y comportamiento claros. **Alta:** interacciones difíciles de reproducir, coordinación distribuida, alternativas de diseño relevantes o incertidumbre técnica tras investigar.
- **Riesgo bajo:** efecto acotado y reversible. **Medio:** afecta un flujo de usuario con recuperación sencilla. **Alto:** afecta permisos, aislamiento de organizaciones, integridad de datos, concurrencia o compatibilidad. **Crítico:** puede producir pérdida irreversible de datos, exposición de información entre organizaciones o efectos externos irreversibles a escala.
- Evaluar complejidad y riesgo por separado: un cambio de una línea puede tener riesgo alto. La cantidad de archivos, la duración de la tarea y que sea full stack no justifican Astra por sí solas. Clasificar cada entrega de una épica, no asignar el modelo más costoso a toda la épica.

| Condición (aplicar la de mayor prioridad) | Revisión |
| --- | --- |
| Riesgo crítico, o complejidad alta junto con riesgo alto, o una duda técnica relevante que persiste tras la revisión de Sol | Astra 6.3 Medium (`gpt-6.3-astra`, `medium`), sobre el problema concreto |
| Complejidad alta o riesgo alto, sin la condición anterior | Sol 6.2 High (`gpt-6.2-sol`, `high`) |
| Resto de entregas que requieren revisión independiente | Sol 6.2 Medium (`gpt-6.2-sol`, `medium`) |
| Documentación o ajuste trivial sin impacto funcional, operativo ni en reglas sensibles | Revisión del principal; sin subagente obligatorio |

- El principal conserva el modelo elegido para la sesión. Al crear el revisor, seleccionar explícitamente el modelo y esfuerzo de la tabla, con contexto independiente. Astra 6.3 High o superior queda reservado a un pedido explícito del usuario; no escalarlo automáticamente.
- Entregar al revisor objetivo, criterios, checkout/base de comparación, archivos o diff de la entrega y resultados de checks. Debe leer las guías aplicables y ampliar a las dependencias necesarias, sin releer todo el sistema ni recibir todo el historial de implementación por defecto.
- El revisor no edita: informa problemas comprobables con gravedad, ubicación, escenario y evidencia, además de límites de verificación. No exige cambios por preferencias de estilo ni inventa hallazgos. El principal comprueba los hallazgos, corrige los confirmados y justifica los descartados.
- Tras las correcciones, reutilizar el revisor para comprobar el nuevo diff y su impacto. No repetir la revisión completa ni agregar otro revisor sin una incertidumbre concreta. Recalificar si aparecen dependencias o riesgos nuevos; un fallo de red, permisos del entorno o falta de credenciales no se resuelve escalando de modelo.
- Si el modelo elegido no está disponible o no se puede ejecutar la revisión, informar el bloqueo y la revisión pendiente; no sustituirlo silenciosamente ni declarar una revisión aprobada. La revisión complementa los checks del repo y no garantiza ausencia de bugs.

Los perfiles opcionales de revisión corresponden a esta tabla: `reviewer_standard` (Sol 6.2 Medium), `reviewer_risk` (Sol 6.2 High) y `reviewer_complex` (Astra 6.3 Medium). Se pueden instalar en Codex local. En otros clientes, usar la delegación disponible con el modelo y esfuerzo explícitos.

## Flujo de desarrollo

1. **Definir.** Para un bug, registrar reproducción, resultado actual y esperado. Para una mejora, definir el objetivo y cómo verificarlo. Usar un issue si el trabajo se va a seguir, retomar o repartir. Para un cambio chico, el PR puede llevar ese contexto. Usar un issue padre como épica si hay varias entregas verificables, con un sub-issue por entrega. Si el trabajo parte de una regla de negocio, un flujo o una pantalla, definirlo de forma comprobable: para una regla, un caso aceptado y uno rechazado; para un flujo, rol, acción y resultado observable; para una pantalla, los estados que importan.
2. **Decidir el enfoque.** Clasificar complejidad, riesgo y revisor según Clasificación y revisión. Ejecutar directamente si el cambio es claro. Preparar un plan breve si hay decisiones de diseño, migraciones o dependencias entre repositorios. Si otra sesión ejecuta, dejar en el issue o plan acordado las decisiones, el orden, las rutas relevantes y la verificación esperada.
3. **Implementar.** Para trabajo nuevo, usar una rama corta por tarea en cada repo afectado, basada en la rama de integración del repo actualizada. Al retomar una tarea, continuar su rama y sus issues; no recrearlos. Nombrar ramas `fix/<descripción>` o `feat/<descripción>`, con el número del issue si existe. Si no se puede actualizar la base, indicar la referencia disponible y continuar lo independiente. Usar un worktree si los cambios locales deben permanecer en su checkout. Para preparar commits, seguir `.agent-workflow/commits.md`.
4. **Validar.** Ejecutar los checks aplicables del repo y comprobar el resultado observable. Para bugs reproducibles, reutilizar, ajustar o agregar una prueba de regresión y comprobar que falla antes y pasa después cuando se pueda ejecutar la versión anterior de forma aislada. Para comportamiento nuevo, cubrir los criterios relevantes. No duplicar cobertura existente, agregar tests que solo copien la implementación ni exigir una falla artificial para documentación o ajustes visuales; verificar estos últimos en pantalla. Informar por separado lo aprobado, fallido y no ejecutado, incluido cualquier impedimento para verificar el antes. Repetir checks ya aprobados solo si hubo cambios que los afecten o nueva evidencia de riesgo.
5. **Integrar.** Crear commits, push, PR y merge según el alcance autorizado; una revisión no implica publicar. Cuando corresponda, abrir el PR hacia la rama de integración del repo. En una épica, abrir un PR por sub-issue cuando pueda integrarse de forma independiente; si un PR reúne varios, indicar el motivo. Revisar el diff final y los checks de CI antes del squash merge. Si hay un issue, referenciarlo en el PR y usar `Closes` solo cuando ese merge complete la tarea.

Si la tarea cruza API y WEB, usar un solo issue, enlazar los dos PR y registrar el orden de merge o despliegue si hay dependencias. Probar ambas ramas juntas y cerrar el issue cuando toda la corrección esté integrada.

## Ejecución de épicas y bloqueos

- Cuando se pida una tarea o épica completa, avanzar entre entregas sin pedir autorización nuevamente para cada sub-issue. Revisar primero qué está implementado, integrado y pendiente.
- Si falta GitHub, credenciales o un entorno, registrar el bloqueo concreto y continuar las entregas independientes. No dar por completada una integración o un despliegue que no se verificó.
- Mantener el estado y las decisiones en el issue o plan vigente, sin crear documentos paralelos para la misma tarea. Marcar los planes reemplazados como históricos.
- Cerrar con un resumen breve del resultado, validaciones y pendientes reales. Los errores ajenos al alcance se informan; no se corrigen por oportunidad.

## Integración y cierre

- Si varias entregas cambian el mismo contrato, revisar el diff combinado contra la base de integración y probar los consumidores afectados. Comprobar permisos, errores y compatibilidad entre versiones durante el despliegue.
- Para migraciones y cambios operativos, definir orden, verificación de datos, señales para detener el despliegue y un procedimiento de reversión o recuperación probado en un entorno aislado. Explicitar pasos irreversibles antes de ejecutarlos.
- Dar una entrega por terminada al cumplir sus criterios, verificar los checks aplicables y resolver los hallazgos confirmados. Si falta una revisión requerida, registrar el bloqueo. Distinguir implementado, validado, revisado, integrado y, cuando corresponda, desplegado y verificado en destino.
- Cerrar la épica cuando se cumpla el resultado acordado, incluidos los pasos operativos que formen parte del alcance. Un merge por sí solo no acredita un despliegue.
