# Página MDA · MDA-004.5

Historia local de Thomas Thompson y Charlotte Collins. El panel privado publica y habilita contenido. La API consulta PostgreSQL y devuelve proyecciones públicas. Next.js presenta el muro, el hilo, los perfiles de personajes y las páginas de recortes.

## Versiones

| Componente | Versión |
| --- | --- |
| SDK .NET | 10.0.113, fijado en `global.json` |
| ASP.NET Core | 10.0.13 en el entorno probado |
| EF Core y dotnet-ef | 10.0.13 |
| Proveedor Npgsql para EF Core | 10.0.3 |
| PostgreSQL objetivo | 18.6 |
| Node.js LTS y npm probados | 24.23.0 y 11.21.3 |
| Next.js, React y TypeScript | 16.5.0, 19.2.3 y 5.9.3 |

NuGet usa un `packages.lock.json` por proyecto y npm usa `web/package-lock.json`. Los avatares provienen del prototipo aprobado. Los textos precargados en el panel son ejemplos provisionales.

## Preparar PostgreSQL

Ejecuta estos pasos con un motor Docker accesible y un contenedor nuevo para la prueba. El puerto se limita a la interfaz local y el volumen conserva la historia entre reinicios.

```bash
read -rsp 'Contraseña local de PostgreSQL para mda_admin: ' POSTGRES_PASSWORD
printf '\n'
export POSTGRES_PASSWORD
docker run --name mda-postgres --detach \
  --publish 127.0.0.1:55432:5432 \
  --env POSTGRES_USER=mda_admin --env POSTGRES_DB=mda \
  --env POSTGRES_PASSWORD \
  --volume mda-pg18:/var/lib/postgresql \
  postgres:18.6
unset POSTGRES_PASSWORD
docker exec mda-postgres pg_isready -U mda_admin -d mda
```

Si el contenedor ya existe y está detenido, usa `docker start mda-postgres`. Espera a que `pg_isready` confirme que acepta conexiones.

Desde la raíz del repositorio, compila y restaura la herramienta local de migraciones.

```bash
dotnet restore --locked-mode
dotnet build --no-restore
dotnet tool restore
```

Si la distribución de Arch del SDK informa `NETSDK1226` o un paquete `Microsoft.NETCore.App.Host.arch-x64` faltante, agrega `-p:AllowMissingPrunePackageData=true -p:UseAppHost=false` a los comandos de restauración y compilación. Los comandos de abajo ejecutan las DLL directamente.

Suministra la cadena del administrador de PostgreSQL y aplica la migración. Incluye en ella la contraseña elegida al crear el contenedor. Las lecturas con `read -s` evitan guardarla en el historial de comandos.

```bash
read -rsp 'Cadena Npgsql de migración (Host=127.0.0.1;Port=55432;Database=mda;Username=mda_admin;Password=…): ' ConnectionStrings__Mda
printf '\n'
export ConnectionStrings__Mda
dotnet ef database update --project src/Mda.Core --startup-project src/Mda.Panel --no-build
unset ConnectionStrings__Mda
```

Después de migrar, crea los roles del panel y de la API. `\password` solicita la contraseña de forma interactiva.

```bash
docker exec -it mda-postgres psql -U mda_admin -d mda
```

```sql
CREATE ROLE mda_editor LOGIN;
\password mda_editor
CREATE ROLE mda_reader LOGIN;
\password mda_reader
GRANT CONNECT ON DATABASE mda TO mda_editor, mda_reader;
GRANT USAGE ON SCHEMA public TO mda_editor, mda_reader;
GRANT SELECT, INSERT, UPDATE ON TABLE public."Stories" TO mda_editor;
GRANT SELECT ON TABLE public."Stories" TO mda_reader;
GRANT SELECT, INSERT, UPDATE ON TABLE public."Characters" TO mda_editor;
GRANT SELECT, INSERT ON TABLE public."CharacterPosts" TO mda_editor;
GRANT UPDATE ("CharacterId", "NarrativeAt", "Text", "PublishedAt")
    ON TABLE public."CharacterPosts" TO mda_editor;
GRANT SELECT ON TABLE public."Characters", public."CharacterPosts" TO mda_reader;
GRANT SELECT, INSERT ON TABLE public."CharacterReplies" TO mda_editor;
GRANT SELECT, INSERT, DELETE ON TABLE public."PostLikes" TO mda_editor;
GRANT SELECT ON TABLE public."CharacterReplies", public."PostLikes" TO mda_reader;
GRANT SELECT, INSERT, UPDATE ON TABLE public."PostClippings" TO mda_editor;
GRANT SELECT ON TABLE public."PostClippings" TO mda_reader;
\q
```

El rol administrador se usa para preparar la base y aplicar migraciones. Durante la ejecución, el panel usa `mda_editor` y la API usa `mda_reader`. En el sitio público solo se exponen los campos de las proyecciones de lectura definidas en C#.

## Iniciar las aplicaciones

**Panel**, en una terminal con la cadena de `mda_editor`.

```bash
read -rsp 'Cadena Npgsql del editor (Host=127.0.0.1;Port=55432;Database=mda;Username=mda_editor;Password=…): ' ConnectionStrings__Mda
printf '\n'
export ConnectionStrings__Mda
export Editor__Username=autor
export PublicSiteUrl=http://127.0.0.1:5100
read -rsp 'Contraseña del panel editorial local: ' Editor__Password
printf '\n'
export Editor__Password
dotnet src/Mda.Panel/bin/Debug/net10.0/Mda.Panel.dll --urls http://127.0.0.1:5102
```

**API**, en otra terminal, con la cadena de `mda_reader`.

```bash
read -rsp 'Cadena Npgsql de lectura (Host=127.0.0.1;Port=55432;Database=mda;Username=mda_reader;Password=…): ' ConnectionStrings__Mda
printf '\n'
export ConnectionStrings__Mda
dotnet src/Mda.Api/bin/Debug/net10.0/Mda.Api.dll --urls http://127.0.0.1:5101
```

**Sitio público**, en otra terminal con Node 24.23.0 activo.

```bash
cd web
npm ci
npm run build
MDA_API_URL=http://127.0.0.1:5101 npm run start -- --hostname 127.0.0.1 --port 5100
```

El inicio de sesión del panel está en `http://127.0.0.1:5102/Login`. El sitio público abre en `http://127.0.0.1:5100`.

## Gestionar personajes

En el panel, abre **Personajes**. Usa **Crear personaje** para agregar un perfil o **Editar** junto al nombre del perfil que quieres cambiar. Cada perfil tiene una ruta pública estable que puedes consultar debajo del formulario. El nombre visible admite hasta 80 caracteres y la biografía hasta 500.

Para una base existente de MDA-003, aplica la migración con el administrador y ejecuta los permisos de las tablas nuevas antes de iniciar la API y el panel. La migración incorpora a Thomas y Charlotte con sus identificadores históricos. Sus biografías quedan vacías hasta que se editen desde el panel.

## Gestionar publicaciones

En **Publicaciones**, elige el personaje, asigna una fecha narrativa de octubre de 2007 y escribe el texto. Pulsa **Guardar borrador**. El listado muestra el estado **Borrador** y permite volver a editar los tres campos. Pulsa **Publicar** para hacer pública la versión guardada. El panel confirma la acción y enlaza al hilo. El muro y el listado se ordenan por fecha narrativa, y la fecha real de publicación se guarda en UTC.

Usa **Corregir texto** para editar un hilo publicado. Conserva su URL, personaje, fechas e interacciones. Los hilos nuevos reciben una ruta estable al guardar el borrador. El hilo histórico de Biblioteca conserva su ruta y las reglas de su recorte.

Para actualizar desde MDA-004.4, respalda la base, aplica la migración `PostDrafts` con el rol administrador y concede al editor el permiso `UPDATE` de `CharacterPosts` indicado arriba. La migración conserva las fechas de publicación existentes y permite guardar borradores sin fecha real de publicación. La reversión se detiene si hay borradores. Para volver a MDA-004.4 con el estado anterior a la migración, restaura el respaldo correspondiente.

## Gestionar respuestas y Me gusta

En **Publicaciones**, abre **Gestionar respuestas y Me gusta** en el hilo que quieres editar. Selecciona un personaje, escribe la respuesta y asigna una fecha narrativa de octubre de 2007 igual o posterior a la de la publicación. El panel confirma el guardado y muestra las respuestas en orden narrativo. Puedes añadir un Me gusta por personaje y retirarlo desde la lista de reacciones. La API expone `replies`, `likes` y `likeCount` en el muro y en cada hilo.

La migración `PostInteractions` copia el hilo de la biblioteca, la respuesta original y el Me gusta a las tablas que usa el flujo general. El primer aporte de Charlotte por orden de publicación sigue siendo el que enlaza al recorte cuando se habilita. En una base existente, haz un respaldo antes de migrar y aplica los permisos de las dos tablas nuevas antes de iniciar los servicios. Revertir la migración elimina las interacciones de estas tablas. Para recuperar el estado previo, restaura el respaldo con la versión anterior de la aplicación. Conserva además un respaldo del estado actual si ya registraste interacciones nuevas.

## Gestionar recortes

Abre **Recortes**, selecciona una publicación y pulsa **Abrir publicación**. Revisa el hilo asociado, ingresa el título y el texto y pulsa **Guardar borrador**. Puedes editar el borrador sin cambiar la ruta que se asignó al primer guardado. Cada publicación admite un recorte.

Pulsa **Habilitar recorte guardado** para publicar la versión almacenada. El enlace aparece en el hilo asociado y la página del recorte permite regresar a ese hilo. Biblioteca conserva la ruta `/recortes/recorte-del-jueves`, la fecha narrativa de la respuesta y el enlace en la primera respuesta publicada por Charlotte. Su borrador requiere esa respuesta para habilitarse.

La migración `PostClippings` traslada el recorte de Biblioteca con su texto y estado. Para una base existente de MDA-004.3, respalda la base, aplica la migración con el rol administrador y concede los permisos de `PostClippings` antes de iniciar los servicios. Para volver a MDA-004.3 conservando los datos, restaura el respaldo correspondiente. La migración inversa recupera el texto y la fecha de habilitación de Biblioteca en el esquema anterior y elimina los demás recortes.

## Verificar la historia

1. Inicia sesión, guarda un borrador y cambia su personaje, fecha narrativa y texto. Comprueba que su ruta devuelve 404 en la API y en el sitio. Publícalo y verifica que su ruta devuelve 200 y que el hilo aparece en su posición narrativa. Desde **Gestionar respuestas y Me gusta**, agrega una respuesta y un Me gusta para probar las interacciones.
2. En **Recortes**, selecciona el hilo publicado, crea un borrador y vuelve a guardarlo con un título distinto. Confirma el estado **Borrador** y que la ruta asignada sigue igual. Usa el último segmento de esa ruta en las consultas.

   ```bash
   curl -i "http://127.0.0.1:5101/clippings/$recorte_slug"
   curl -i "http://127.0.0.1:5100/recortes/$recorte_slug"
   ```

3. Confirma que ambas consultas devuelven 404 y que el hilo sigue visible sin el enlace ni el título o cuerpo del borrador en su respuesta pública. Verifica que una sesión anónima que intente abrir **Recortes** sea remitida al inicio de sesión.
4. En el panel, pulsa **Habilitar recorte guardado**. Confirma el estado **Habilitado** y repite las consultas con los mismos procesos en ejecución. Deben devolver 200. Comprueba que el enlace nuevo aparece en el hilo asociado y, si la base contiene Biblioteca, que su enlace sigue apuntando al recorte histórico.

La fecha narrativa se almacena como hora del cómic sin zona horaria. Las operaciones editoriales registran sus instantes reales en UTC. Una solicitud nueva al sitio consulta la API sin reutilizar respuestas anteriores.
