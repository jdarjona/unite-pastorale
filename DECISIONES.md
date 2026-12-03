# Decisiones del proyecto

Resumen de las decisiones acordadas para que el desarrollo pueda retomarse sin depender del historial de conversaciones.

**Última actualización:** 2026-12-03

## Arquitectura y datos

- El frontend es React con Vite (`src/web`); la API es ASP.NET Core 9 (`src/UnidadPastoral.Api`).
- PostgreSQL en Neon es la base de datos de desarrollo y producción. SQLite se retiró del proyecto.
- El desarrollo local utiliza la rama Neon `development`, separada de `production`. La API debe rechazar el arranque local si `NEON_BRANCH` no está configurado o apunta a `production`.
- La API usa la conexión pooled `DATABASE_URL` para las consultas y la conexión directa `DATABASE_URL_UNPOOLED` para migraciones.
- Las migraciones se aplican al arrancar la API. La migración de cuentas editoras se aplicó a `development`.
- Las fotos y documentos se guardan en Neon Object Storage, en el bucket `assets`, asociado a la misma rama que la base de datos. El almacenamiento local de archivos es solo un fallback si faltan las credenciales S3; no es la configuración local prevista.
- No guardar secretos en Git ni reutilizar para desarrollo las credenciales de producción. En local, guardar los secretos de la API con .NET User Secrets; la configuración pública de Vite va en `src/web/.env.local`, ignorado por Git.
- La web local usa `http://localhost:5173`, la API `http://localhost:5214` y Vite reenvía `/api` y `/uploads` a la API.

## Identidad y permisos

- Auth0 autentica a los usuarios; Google es el proveedor de acceso utilizado actualmente. El sitio público no requiere autenticación.
- El identificador estable de la cuenta es el `sub` de Auth0. El email y el nombre enviados por el frontend son solo datos de perfil, nunca criterios de autorización.
- Auth0 autentica a los usuarios y es la fuente de verdad del rol global `SuperAdmin`. El rol Auth0 `SuperAdmin` concede la permission `manage:publisher-accounts`, que la API valida en el access token firmado.
- Neon conserva el estado de cada cuenta y las asignaciones de parroquias. El primer inicio de sesión de un usuario sin permiso SuperAdmin crea su cuenta en estado `Pending`; un SuperAdmin debe aprobarla y asignarle parroquias.
- `SuperAdmin` puede administrar todos los contenidos, todas las parroquias y las cuentas editoras. Su rol se concede o revoca en Auth0, no desde la interfaz de la aplicación.
- `ParishManager` puede gestionar contenido únicamente de una o varias parroquias asignadas; no puede administrar usuarios. El contenido sin parroquia asignada es exclusivo de SuperAdmin.
- La API valida cada operación de escritura en el servidor. Los filtros de la interfaz solo mejoran la experiencia y no sustituyen esa validación.
- En Auth0, activar RBAC y la inclusión de permissions en el access token; conceder `manage:publisher-accounts` al rol `SuperAdmin`.
- En Auth0, la SPA debe estar autorizada para solicitar tokens para la API; el identificador de audiencia debe coincidir entre frontend y API. La API usa RS256.

## Datos de demostración y despliegue

- Los datos de demostración se importan desde `src/UnidadPastoral.Api/demo-data/snapshot.json`, no desde SQLite.
- `Demo__ImportSnapshot=true` solo se debe usar para inicializar una base vacía y con Object Storage ya configurado. No activarlo en la rama `development` poblada ni en una base con datos existentes.
- El despliegue previsto es frontend en Vercel, API en Render y datos/archivos en Neon. La configuración de producción debe usar sus propias credenciales y el mismo tenant/audience de Auth0 configurado para la aplicación.
- El repositorio remoto es `jdarjona/unidad-pastoral`; la rama indicada actualmente para publicar es `master`.

## Pendiente de configuración

- Configurar en Auth0 RBAC y la permission `manage:publisher-accounts`, asignarla al rol `SuperAdmin` y dar ese rol a la cuenta Google administradora.
