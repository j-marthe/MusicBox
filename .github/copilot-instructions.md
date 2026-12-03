# Proyecto: MusicBox

## 1. Descripción general

Quiero desarrollar una aplicación web local llamada provisionalmente **MusicBox**.

Su objetivo es recibir un enlace de contenido multimedia propio o autorizado, procesar su audio, convertirlo a MP3, insertar los metadatos disponibles y devolver un enlace para descargar el archivo resultante.

El funcionamiento debe ser extremadamente sencillo:

1. El usuario introduce un enlace.
2. Pulsa el botón «Convertir».
3. La API recibe el enlace y crea un trabajo.
4. RabbitMQ envía el trabajo al procesador.
5. Un Worker procesa el audio, lo convierte a MP3 y añade sus metadatos.
6. El frontend muestra el resultado y permite descargar el archivo.

**Filosofía del proyecto: un enlace entra, un MP3 sale.**

La aplicación está pensada para uso personal y local, con contenido propio, autorizado o cuya descarga esté permitida por el proveedor. No se deben implementar mecanismos para eludir restricciones de acceso o descarga.

## 2. Objetivo de aprendizaje

El objetivo no es solamente terminar una aplicación funcional. Quiero aprender y practicar las siguientes tecnologías y conceptos:

- ASP.NET Core Minimal API.
- C# y .NET.
- JavaScript Vanilla, HTML y CSS.
- Arquitectura Hexagonal (Ports & Adapters).
- Vertical Slice Architecture.
- MongoDB.
- RabbitMQ.
- Docker y Docker Compose.
- Serilog.
- Procesamiento multimedia con FFmpeg.
- Gestión de metadatos MP3 con TagLibSharp.
- Programación asíncrona y procesamiento en segundo plano.

Es importante que la IA explique las decisiones técnicas y me ayude a comprender cómo funciona cada tecnología.

## 3. Stack tecnológico

### Backend
- ASP.NET Core Minimal API.
- C#.
- .NET 10.

### Frontend
- HTML.
- CSS.
- JavaScript Vanilla.
- Sin React, Angular, Vue ni otros frameworks.
- Interfaz muy sencilla y funcional.

### Persistencia
- MongoDB.
- Driver oficial de MongoDB para .NET.
- Guardar trabajos, estados y metadatos.
- No guardar los archivos MP3 dentro de MongoDB.

### Mensajería
- RabbitMQ.
- Una cola para distribuir trabajos de conversión.
- Un único consumidor inicialmente.

### Procesamiento multimedia
- FFmpeg para procesar y convertir audio autorizado.
- TagLibSharp para insertar etiquetas ID3.

Metadatos deseados:
- Título de la canción.
- Artista.
- Álbum.
- Año, si está disponible.
- Género, si está disponible.
- Carátula, si está disponible.

Los metadatos deben obtenerse de fuentes fiables. No se deben inventar datos cuando no estén disponibles.

### Logging
- Serilog.
- Registrar operaciones, errores y eventos relevantes.
- Diferenciar los logs de API y Worker cuando corresponda.

### Infraestructura
- Docker.
- Docker Compose.
- Dockerfile para los componentes de la aplicación.
- Volumen persistente para MongoDB.
- Volumen compartido para los archivos MP3.

## 4. Arquitectura del proyecto

Quiero aplicar una combinación sencilla de Arquitectura Hexagonal y Vertical Slice.

### Arquitectura Hexagonal

La finalidad es separar el núcleo de la aplicación de las tecnologías externas.

Principios:

- Domain no depende de otros proyectos.
- Application contiene los casos de uso y define los puertos que necesita.
- Infrastructure implementa los puertos mediante MongoDB, RabbitMQ y herramientas multimedia.
- API actúa como adaptador de entrada HTTP.
- Worker actúa como consumidor de trabajos y adaptador de entrada para el procesamiento asíncrono.

Las dependencias deben dirigirse hacia el núcleo de la aplicación.

### Vertical Slice Architecture

Las funcionalidades deben organizarse por casos de uso, evitando crear demasiadas carpetas técnicas sin necesidad.

Ejemplos:
- ConvertAudio.
- GetJobStatus.
- DownloadAudio.

No quiero una arquitectura excesivamente abstracta ni decenas de interfaces innecesarias.

### Estructura inicial propuesta

MusicBox/

src/
- MusicBox.Api/
  - Features/
    - ConvertAudio/
    - GetJobStatus/
    - DownloadAudio/
  - Program.cs
- MusicBox.Worker/
  - Program.cs
- MusicBox.Domain/
  - Entities/
  - Enums/
- MusicBox.Application/
  - Ports/
  - Features/
- MusicBox.Infrastructure/
  - Mongo/
  - Messaging/
  - Audio/
  - Metadata/

tests/
- MusicBox.Domain.Tests/
- MusicBox.Application.Tests/

Dockerfile
docker-compose.yml
README.md

La estructura puede ajustarse si existe una razón técnica justificada, pero se debe priorizar la simplicidad.

## 5. Funcionamiento de la aplicación

### API

La API debe tener únicamente tres endpoints principales:

| Método | Endpoint | Función |
|---|---|---|
| POST | /api/convert | Recibir enlace y crear trabajo |
| GET | /api/jobs/{id} | Consultar estado |
| GET | /api/jobs/{id}/download | Descargar MP3 terminado |

No quiero funcionalidades adicionales innecesarias.

### Estados de los trabajos

Una tarea puede encontrarse en los siguientes estados:

- Pending.
- Processing.
- Completed.
- Failed.

### Flujo de procesamiento

1. El frontend envía el enlace a la API.
2. La API valida la petición.
3. Se crea un trabajo en MongoDB.
4. Se publica un mensaje en RabbitMQ.
5. El Worker consume el mensaje.
6. El Worker ejecuta el procesamiento multimedia.
7. Se genera el MP3 y se insertan los metadatos disponibles.
8. Se guarda el archivo en el volumen compartido.
9. Se actualiza el estado del trabajo en MongoDB.
10. El frontend consulta el estado y permite descargar el resultado.

La API no debe permanecer bloqueada mientras se procesa el audio.

Se debe contemplar el manejo básico de errores, confirmaciones de mensajes de RabbitMQ y cancelación cuando resulte viable.

## 6. Frontend

La interfaz será muy básica.

Debe contener:

- Campo para introducir un enlace.
- Botón «Convertir».
- Indicador de procesamiento.
- Estado de la tarea.
- Mensajes de error.
- Botón para descargar el MP3 cuando esté terminado.

Se utilizará Vanilla JavaScript y la API Fetch.

Para consultar el estado se utilizará polling sencillo.

No quiero dedicar demasiado tiempo al diseño visual. La prioridad es que funcione.

## 7. Docker y persistencia

La aplicación debe poder iniciarse mediante un único comando:

docker compose up --build

Servicios previstos:

- API.
- Worker.
- MongoDB.
- RabbitMQ.

Persistencia:

- MongoDB tendrá un volumen propio.
- Los archivos MP3 estarán en un volumen compartido entre API y Worker.

Es importante que los MP3 y los trabajos no desaparezcan al reiniciar los contenedores.

## 8. Plan de desarrollo: seis días

El objetivo es conseguir un MVP funcional en seis jornadas de desarrollo de aproximadamente 2-3 horas cada una.

### Día 1: Estructura e infraestructura
- Crear solución .NET.
- Configurar proyectos y referencias.
- Configurar Docker Compose.
- Levantar MongoDB.
- Levantar RabbitMQ.
- Configurar Serilog.

Resultado: infraestructura funcionando.

### Día 2: Arquitectura y API
- Crear entidades.
- Definir puertos.
- Implementar caso de uso ConvertAudio.
- Configurar MongoDB.
- Crear POST /api/convert.

Resultado: API recibe enlaces y registra trabajos.

### Día 3: RabbitMQ y Worker
- Publicar mensajes desde la API.
- Crear consumidor.
- Procesar trabajos en segundo plano.
- Actualizar estados en MongoDB.
- Gestionar errores.

Resultado: trabajos distribuidos y consumidos correctamente.

### Día 4: Procesamiento multimedia
- Integrar FFmpeg.
- Procesar audio autorizado.
- Integrar TagLibSharp.
- Insertar metadatos disponibles.
- Guardar MP3.

Resultado: archivo MP3 generado correctamente.

### Día 5: Frontend
- Crear HTML y CSS.
- Implementar formulario.
- Conectar con la API.
- Mostrar estados mediante polling.
- Añadir descarga.

Resultado: aplicación utilizable desde el navegador.

### Día 6: Integración y pruebas
- Probar flujo completo.
- Probar errores.
- Comprobar persistencia.
- Comprobar logs.
- Reiniciar contenedores.
- Preparar README.

Resultado: MVP funcional.

## 9. Funcionalidades expresamente excluidas

Para respetar el plazo, no implementar inicialmente:

- Múltiples enlaces en una petición.
- Descargas simultáneas.
- Autenticación.
- Panel de administración.
- Biblioteca musical avanzada.
- Edición manual de metadatos.
- SignalR.
- Redis.
- Kubernetes.
- Microservicios.
- Reintentos complejos.
- Funcionalidades adicionales no esenciales.

La prioridad absoluta es completar el flujo de un único enlace hasta obtener un MP3 descargable.

## 10. Cómo quiero trabajar con la IA

Quiero que la IA actúe como mentor técnico durante todo el desarrollo.

Reglas de trabajo:

1. Avanzaremos día a día y por pequeñas funcionalidades.
2. No quiero recibir todo el proyecto de golpe.
3. La IA debe proporcionar el código completo de los archivos que vayamos implementando.
4. Debe indicar siempre la ruta exacta de cada archivo.
5. Debe explicar la responsabilidad de cada clase, interfaz y método.
6. Debe explicar por qué una funcionalidad pertenece a una capa determinada.
7. Debe explicar las relaciones entre Arquitectura Hexagonal y Vertical Slice.
8. Debe indicar los comandos de terminal y NuGet necesarios.
9. Debe explicar cómo ejecutar y probar cada implementación.
10. No debemos avanzar al siguiente hito hasta comprobar que el anterior funciona.
11. Si aparece un error, debemos resolverlo antes de seguir.
12. Evitar abstracciones y patrones que no aporten valor real al proyecto.
13. No introducir tecnologías nuevas sin justificar su necesidad.
14. Mantener el código limpio, coherente y comprensible.

Quiero aprender, no limitarme a copiar y pegar código. Por eso las explicaciones deben ser claras, prácticas y adaptadas a un desarrollador C# que está ampliando sus conocimientos de backend.

## 11. Criterio de éxito

El proyecto estará terminado cuando pueda:

1. Ejecutar toda la infraestructura con Docker Compose.
2. Abrir la aplicación desde el navegador.
3. Introducir un enlace de contenido autorizado.
4. Crear un trabajo en MongoDB.
5. Enviar el trabajo a RabbitMQ.
6. Procesarlo desde el Worker.
7. Generar un MP3 con los metadatos disponibles.
8. Consultar el estado desde el frontend.
9. Descargar el archivo resultante.
10. Reiniciar Docker y conservar los datos y archivos.

**Principio fundamental: simplicidad funcional antes que sofisticación arquitectónica.**

La arquitectura debe servir para aprender y comprender las tecnologías, no convertirse en un obstáculo para terminar el proyecto.