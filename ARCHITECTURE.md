# Estructura del Proyecto MusicBox

## Estado Actual

La solución está organizada siguiendo **Arquitectura Hexagonal + Vertical Slice**. Aquí te muestro por qué cada proyecto existe y cómo se conectan.

## Proyectos y Sus Responsabilidades

### 1. `MusicBox.Domain` (Núcleo)
**Localización:** `src/MusicBox.Domain/`

**Responsabilidad:** Entidades y lógica de negocio pura.

**Características:**
- NO depende de ningún otro proyecto
- Contiene:
  - Entidades (Job, Audio, etc.)
  - Enums (JobStatus, etc.)
  - Interfaces de dominio (si las hay)
  - Reglas de negocio puras

**Ejemplos que irán aquí:**
```csharp
// MusicBox.Domain/Entities/Job.cs
public class Job
{
	public string Id { get; set; }
	public string Url { get; set; }
	public JobStatus Status { get; set; }
	public DateTime CreatedAt { get; set; }
}

// MusicBox.Domain/Enums/JobStatus.cs
public enum JobStatus { Pending, Processing, Completed, Failed }
```

**Por qué:** Queremos que las entidades sean agnósticas de tecnología. No saben si se guardan en MongoDB, PostgreSQL o un archivo de texto.

---

### 2. `MusicBox.Application` (Lógica de Casos de Uso)
**Localización:** `src/MusicBox.Application/`

**Responsabilidad:** Orquestar casos de uso usando los puertos (interfaces).

**Características:**
- Depende de: `MusicBox.Domain`
- NO depende de: Infrastructure, tecnologías externas
- Contiene:
  - Puertos (interfaces) como `IJobRepository`, `IJobMessagePublisher`
  - Handlers/UseCases que implementan la lógica de negocio
  - DTOs (Request/Response)

**Estructura:**
```
MusicBox.Application/
├── Ports/
│   ├── IJobRepository.cs          // "Necesito guardar un Job"
│   ├── IJobMessagePublisher.cs    // "Necesito publicar un mensaje"
│   └── ...
├── Features/
│   ├── ConvertAudio/
│   │   ├── ConvertAudioHandler.cs
│   │   ├── ConvertAudioRequest.cs
│   │   └── ConvertAudioResponse.cs
│   ├── GetJobStatus/
│   │   ├── GetJobStatusHandler.cs
│   │   ├── GetJobStatusRequest.cs
│   │   └── GetJobStatusResponse.cs
│   └── ...
```

**Ejemplo:**
```csharp
// MusicBox.Application/Ports/IJobRepository.cs
public interface IJobRepository
{
	Task<Job> CreateAsync(Job job);
	Task<Job?> GetByIdAsync(string id);
	Task UpdateAsync(Job job);
}

// MusicBox.Application/Features/ConvertAudio/ConvertAudioHandler.cs
public class ConvertAudioHandler
{
	private readonly IJobRepository _jobRepository;
	private readonly IJobMessagePublisher _publisher;

	public ConvertAudioHandler(IJobRepository jobRepository, IJobMessagePublisher publisher)
	{
		_jobRepository = jobRepository;
		_publisher = publisher;
	}

	public async Task<ConvertAudioResponse> HandleAsync(ConvertAudioRequest request)
	{
		// Validar URL
		// Crear Job
		// Guardar en BD (via _jobRepository - no sabe que es MongoDB)
		// Publicar mensaje (via _publisher - no sabe que es RabbitMQ)
		// Retornar respuesta
	}
}
```

**Por qué:** El handler es agnóstico. Si mañana cambias MongoDB por PostgreSQL, el handler no se toca. Solo cambia Infrastructure.

---

### 3. `MusicBox.Infrastructure` (Implementaciones)
**Localización:** `src/MusicBox.Infrastructure/`

**Responsabilidad:** Implementar los puertos definidos en Application usando tecnologías específicas.

**Características:**
- Depende de: `MusicBox.Domain`, `MusicBox.Application`
- Contiene:
  - Implementaciones de IJobRepository (MongoDB)
  - Implementaciones de IJobMessagePublisher (RabbitMQ)
  - Clientes de FFmpeg, TagLibSharp
  - Configuración de DI

**Estructura:**
```
MusicBox.Infrastructure/
├── Mongo/
│   └── JobRepository.cs          // Implementa IJobRepository con MongoDB
├── Messaging/
│   └── RabbitMQPublisher.cs      // Implementa IJobMessagePublisher
├── Audio/
│   └── FFmpegProcessor.cs        // Convierte audio a MP3
├── Metadata/
│   └── TagLibMetadataWriter.cs   // Inserta metadatos con TagLibSharp
└── DependencyInjection.cs        // Configuración de servicios
```

**Ejemplo:**
```csharp
// MusicBox.Infrastructure/Mongo/JobRepository.cs
public class JobRepository : IJobRepository
{
	private readonly IMongoCollection<Job> _collection;

	public async Task<Job> CreateAsync(Job job)
	{
		await _collection.InsertOneAsync(job);
		return job;
	}

	public async Task<Job?> GetByIdAsync(string id)
	{
		return await _collection.Find(j => j.Id == id).FirstOrDefaultAsync();
	}
}

// MusicBox.Infrastructure/DependencyInjection.cs
public static class DependencyInjection
{
	public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
	{
		services.AddScoped<IJobRepository, JobRepository>();
		services.AddScoped<IJobMessagePublisher, RabbitMQPublisher>();
		// ...
		return services;
	}
}
```

**Por qué:** La infraestructura está separada. Los detalles técnicos no "ensucian" la lógica de negocio.

---

### 4. `MusicBox.Api` (Adaptador HTTP)
**Localización:** `src/MusicBox.Api/`

**Responsabilidad:** Recibir peticiones HTTP y entregarlas a los handlers de Application.

**Características:**
- Depende de: `MusicBox.Domain`, `MusicBox.Application`, `MusicBox.Infrastructure`
- Contiene:
  - Endpoints (Minimal API)
  - Modelos HTTP (DTOs específicos de HTTP)
  - Configuración de servicios

**Estructura:**
```
MusicBox.Api/
├── Features/
│   ├── ConvertAudio/
│   │   └── ConvertAudioEndpoint.cs
│   ├── GetJobStatus/
│   │   └── GetJobStatusEndpoint.cs
│   └── DownloadAudio/
│       └── DownloadAudioEndpoint.cs
├── Program.cs                     // Configuración de la aplicación
├── appsettings.json
└── ...
```

**Ejemplo:**
```csharp
// MusicBox.Api/Features/ConvertAudio/ConvertAudioEndpoint.cs
public static class ConvertAudioEndpoint
{
	public static void MapConvertAudio(this WebApplication app)
	{
		app.MapPost("/api/convert", async (ConvertAudioRequest request, ConvertAudioHandler handler) =>
		{
			var response = await handler.HandleAsync(request);
			return Results.Created($"/api/jobs/{response.JobId}", response);
		})
		.WithName("ConvertAudio")
		.WithOpenApi();
	}
}

// En Program.cs
app.MapConvertAudio();
```

**Por qué:** Los endpoints son adaptadores. Transforman HTTP en llamadas a los handlers. Si mañana quieres una API gRPC, creas otro adaptador (otro proyecto) sin tocar Application.

---

### 5. `MusicBox.Worker` (Adaptador RabbitMQ)
**Localización:** `src/MusicBox.Worker/`

**Responsabilidad:** Consumir mensajes de RabbitMQ y procesarlos.

**Características:**
- Depende de: `MusicBox.Domain`, `MusicBox.Application`, `MusicBox.Infrastructure`
- Contiene:
  - Consumidores de RabbitMQ
  - Handlers que ejecutan la lógica de procesamiento

**Estructura:**
```
MusicBox.Worker/
├── Features/
│   └── ConvertAudio/
│       └── ConvertAudioConsumer.cs
├── Program.cs                     // Configuración del Worker
└── ...
```

**Ejemplo:**
```csharp
// MusicBox.Worker/Features/ConvertAudio/ConvertAudioConsumer.cs
public class ConvertAudioConsumer : IMessageConsumer
{
	private readonly ConvertAudioHandler _handler;

	public async Task ConsumeAsync(ConvertAudioRequest request)
	{
		// Worker recibe el mensaje de RabbitMQ
		// Llama al mismo handler que usa la API
		await _handler.HandleAsync(request);
	}
}

// En Program.cs
// Configurar RabbitMQ y registrar consumidores
```

**Por qué:** Worker es otro adaptador. Reutiliza los mismos handlers que la API. La lógica de negocio es una sola, dos formas de entrar (HTTP o mensaje).

---

## Flujo de Dependencias (Hexagonal)

```
┌─────────────────────────────────────────┐
│          ENTRADA (Adaptadores)          │
│  MusicBox.Api (HTTP) │ MusicBox.Worker  │
└──────────────────┬──────────────────────┘
				   │
			┌──────▼──────┐
			│   PUERTOS   │
			│ Application │
			└──────┬──────┘
				   │
		┌──────────▼──────────────┐
		│   NÚCLEO DE NEGOCIO     │
		│      Domain             │
		└──────────┬──────────────┘
				   │
			┌──────▼──────┐
			│   PUERTOS   │
			│ Application │
			└──────┬──────┘
				   │
┌──────────────────▼──────────────────────┐
│       SALIDA (Adaptadores)              │
│    MusicBox.Infrastructure              │
│  MongoDB │ RabbitMQ │ FFmpeg            │
└─────────────────────────────────────────┘
```

**Regla principal:** Las dependencias siempre apuntan hacia el núcleo.
- Api → Application → Domain
- Worker → Application → Domain
- Infrastructure → Application → Domain
- Domain NO depende de nadie

---

## Referencias entre Proyectos

```
MusicBox.Domain
  ↑
  ├─ MusicBox.Application
  ├─ MusicBox.Infrastructure
  ├─ MusicBox.Api
  └─ MusicBox.Worker

MusicBox.Application
  ↑
  ├─ MusicBox.Infrastructure
  ├─ MusicBox.Api
  └─ MusicBox.Worker

MusicBox.Infrastructure
  ↑
  ├─ MusicBox.Api
  └─ MusicBox.Worker
```

---

## Próximos Pasos

Ahora que la estructura está lista, procederemos de forma ordenada:

1. **Día 1 (hoy):** ✅ Estructura de proyectos
2. **Día 2:** Crear entidades Domain + primeros Puertos en Application
3. **Día 3:** Implementar MongoDB en Infrastructure
4. **Día 4:** Crear primer endpoint POST `/api/convert`
5. ...

¿Tienes dudas sobre la estructura? ¿Hay algo que no quede claro sobre por qué está organizado así?
