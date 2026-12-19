using System.Security.Claims;
using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Comedor.Application.Services;
using Comedor.Domain;
using Comedor.Domain.Exceptions;
using Comedor.Infrastructure.Repositories;
using Comedor.Infrastructure.Security;
using Comedor.Migrations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Comedor")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'Comedor'.");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

builder.Services.AddScoped<IServicioRepository, ServicioRepository>();
builder.Services.AddScoped<IProduccionRepository, ProduccionRepository>();
builder.Services.AddScoped<ISaldoQuery, SaldoQuery>();
builder.Services.AddScoped<IEntregaUnitOfWork, EntregaUnitOfWork>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

builder.Services.AddScoped<ServicioService>();
builder.Services.AddScoped<ProduccionService>();
builder.Services.AddScoped<EntregaService>();
builder.Services.AddScoped<SaldoService>();
builder.Services.AddScoped<UsuarioService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "comedor.sesion";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // La API responde 401/403 en lugar de redirigir a una página de login.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };

        // Cada solicitud autenticada confirma que el usuario siga activo y con el mismo rol.
        options.Events.OnValidatePrincipal = async context =>
        {
            var principal = context.Principal;
            var idTexto = principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(idTexto, out var id))
            {
                context.RejectPrincipal();
                return;
            }

            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            var usuario = await usuarios.ObtenerAsync(id, context.HttpContext.RequestAborted);

            if (usuario is null
                || !usuario.Activo
                || !string.Equals(usuario.Rol, principal?.FindFirstValue(ClaimTypes.Role), StringComparison.Ordinal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(Roles.Administrador));
    options.AddPolicy("EncargadoOnly", policy => policy.RequireRole(Roles.Encargado));
});

builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var app = builder.Build();

// Los errores esperados del dominio se traducen sin registrarse como fallos.
// El manejador de excepciones queda como red de seguridad para errores 500.
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error
            ?? new InvalidOperationException("Error no identificado.");
        await EscribirProblemAsync(context, exception);
    });
});

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex) when (EsEsperada(ex))
    {
        await EscribirProblemAsync(context, ex);
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api");

// ----------------------------------------------------------------------------
// Autenticación
// ----------------------------------------------------------------------------
var auth = api.MapGroup("/auth");

auth.MapPost("/login", async (
    LoginRequest request,
    UsuarioService service,
    HttpContext context,
    CancellationToken ct) =>
{
    var sesion = await service.AutenticarAsync(request, ct);

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, sesion.Id.ToString()),
        new Claim(ClaimTypes.Name, sesion.NombreUsuario),
        new Claim(ClaimTypes.GivenName, sesion.NombreCompleto),
        new Claim(ClaimTypes.Role, sesion.Rol)
    };

    var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identidad),
        new AuthenticationProperties { IsPersistent = request.Recordarme });

    return Results.Ok(sesion);
});

auth.MapPost("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
}).RequireAuthorization();

auth.MapGet("/me", (HttpContext context) =>
{
    var principal = context.User;
    var idTexto = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!long.TryParse(idTexto, out var id))
        return Results.Unauthorized();

    return Results.Ok(new SesionResponse(
        id,
        principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
        principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
        principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty));
}).RequireAuthorization();

// ----------------------------------------------------------------------------
// Gestión de usuarios: solo administrador
// ----------------------------------------------------------------------------
var usuariosApi = api.MapGroup("/usuarios").RequireAuthorization("AdminOnly");

usuariosApi.MapGet("", async (UsuarioService service, CancellationToken ct) =>
    Results.Ok(await service.ListarAsync(ct)));

usuariosApi.MapGet("/{id:long}", async (long id, UsuarioService service, CancellationToken ct) =>
    Results.Ok(await service.ObtenerAsync(id, ct)));

usuariosApi.MapPost("", async (CrearUsuarioRequest request, UsuarioService service, CancellationToken ct) =>
{
    var creado = await service.CrearAsync(request, ct);
    return Results.Created($"/api/usuarios/{creado.Id}", creado);
});

usuariosApi.MapPut("/{id:long}", async (
    long id,
    ActualizarUsuarioRequest request,
    UsuarioService service,
    CancellationToken ct) =>
    Results.Ok(await service.ActualizarAsync(id, request, ct)));

usuariosApi.MapDelete("/{id:long}", async (long id, UsuarioService service, CancellationToken ct) =>
{
    await service.EliminarAsync(id, ct);
    return Results.NoContent();
});

// ----------------------------------------------------------------------------
// Operación del comedor: solo encargado
// ----------------------------------------------------------------------------
api.MapPost("/servicios", async (ServicioRequest request, ServicioService service, CancellationToken ct) =>
{
    var creado = await service.CrearAsync(request, ct);
    return Results.Created($"/api/servicios/{creado.Id}/saldo", creado);
}).RequireAuthorization("EncargadoOnly");

api.MapGet("/servicios", async (SaldoService service, CancellationToken ct) =>
    Results.Ok(await service.ListarAsync(ct))).RequireAuthorization("EncargadoOnly");

api.MapGet("/servicios/{id:long}/saldo", async (long id, SaldoService service, CancellationToken ct) =>
    Results.Ok(await service.ObtenerAsync(id, ct))).RequireAuthorization("EncargadoOnly");

api.MapPost("/servicios/{id:long}/producciones", async (
    long id,
    EventoRequest request,
    ProduccionService service,
    CancellationToken ct) =>
{
    var creado = await service.RegistrarAsync(id, request, ct);
    return Results.Created($"/api/servicios/{id}/saldo", creado);
}).RequireAuthorization("EncargadoOnly");

api.MapPost("/servicios/{id:long}/entregas", async (
    long id,
    EventoRequest request,
    EntregaService service,
    CancellationToken ct) =>
{
    var creado = await service.RegistrarAsync(id, request, ct);
    return Results.Created($"/api/servicios/{id}/saldo", creado);
}).RequireAuthorization("EncargadoOnly");

await AplicarMigracionesAsync(app, connectionString);

await CrearAdministradorInicialAsync(app);

app.Run();

static async Task AplicarMigracionesAsync(WebApplication app, string connectionString)
{
    var logger = app.Services
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("Comedor.Migraciones");

    try
    {
        await MigradorBaseDatos.MigrarAsync(connectionString);
        logger.LogInformation("Migraciones de la base de datos aplicadas.");
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "No se pudieron aplicar las migraciones de la base de datos.");
        throw;
    }
}

static bool EsEsperada(Exception exception) =>
    exception is ValidacionException
        or NoEncontradoException
        or ConflictoException
        or NoAutorizadoException
        or SaldoInsuficienteException
        or BadHttpRequestException;

static async Task EscribirProblemAsync(HttpContext context, Exception exception)
{
    var (status, title, detail, type) = exception switch
    {
        ValidacionException ex => (StatusCodes.Status400BadRequest, "Solicitud inválida", ex.Message, "https://comedor.local/errors/validacion"),
        BadHttpRequestException => (StatusCodes.Status400BadRequest, "Solicitud inválida", "La solicitud no tiene un formato válido.", "https://comedor.local/errors/solicitud-invalida"),
        NoAutorizadoException ex => (StatusCodes.Status401Unauthorized, "No autorizado", ex.Message, "https://comedor.local/errors/no-autorizado"),
        NoEncontradoException ex => (StatusCodes.Status404NotFound, "Recurso no encontrado", ex.Message, "https://comedor.local/errors/no-encontrado"),
        ConflictoException ex => (StatusCodes.Status409Conflict, "Conflicto", ex.Message, "https://comedor.local/errors/conflicto"),
        SaldoInsuficienteException ex => (StatusCodes.Status409Conflict, "Disponibilidad insuficiente", $"Disponibles: {ex.Disponibles}; solicitadas: {ex.Solicitadas}", "https://comedor.local/errors/disponibilidad-insuficiente"),
        _ => (StatusCodes.Status500InternalServerError, "Error interno", "Ocurrió un error inesperado.", "https://comedor.local/errors/interno")
    };

    context.Response.StatusCode = status;
    var problem = new ProblemDetails
    {
        Status = status,
        Title = title,
        Detail = detail,
        Type = type,
        Instance = context.Request.Path
    };

    if (exception is SaldoInsuficienteException saldo)
    {
        problem.Extensions["disponibles"] = saldo.Disponibles;
        problem.Extensions["solicitadas"] = saldo.Solicitadas;
    }

    await context.Response.WriteAsJsonAsync(
        problem,
        options: null,
        contentType: "application/problem+json; charset=utf-8",
        cancellationToken: context.RequestAborted);
}

static async Task CrearAdministradorInicialAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var logger = scope.ServiceProvider
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("Comedor.Arranque");

    try
    {
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();

        if (await usuarios.ExisteAlgunoAsync(CancellationToken.None))
            return;

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configurada = app.Configuration["SEED_ADMIN_PASSWORD"];
        var contrasena = string.IsNullOrWhiteSpace(configurada) ? "Admin123!" : configurada;

        await usuarios.CrearAsync(
            "admin",
            "Administrador del sistema",
            hasher.Hash(contrasena),
            Roles.Administrador,
            CancellationToken.None);

        logger.LogWarning(
            "Se creó el administrador inicial 'admin'. Cambie la contraseña después del primer ingreso.");
    }
    catch (Exception ex)
    {
        logger.LogError(
            ex,
            "No se pudo crear el administrador inicial. Verifique la conexión y el esquema de la base de datos.");
    }
}
