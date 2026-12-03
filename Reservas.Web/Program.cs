using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Abstracciones;
using Reservas.Datos;
using Reservas.Flujo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Cuenta/Ingresar";
        o.AccessDeniedPath = "/Cuenta/Denegado";
        o.ExpireTimeSpan = TimeSpan.FromDays(30);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = false;
    });

builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddDatos();
builder.Services.AddFlujo();

var app = builder.Build();

// Usuarios de demostración
using (var alcance = app.Services.CreateScope())
{
    var claveAdmin = app.Configuration["Semilla:ClaveAdmin"];
    var claveEstudiante = app.Configuration["Semilla:ClaveEstudiante"];
    if (string.IsNullOrWhiteSpace(claveAdmin) || string.IsNullOrWhiteSpace(claveEstudiante))
        throw new InvalidOperationException("Faltan las claves de demostración en configuración (Semilla:ClaveAdmin y Semilla:ClaveEstudiante). Configúrelas mediante User Secrets o variables de entorno.");

    var cuentas = alcance.ServiceProvider.GetRequiredService<IServicioCuentas>();
    cuentas.Registrar("admin@reservas.local", "Administrador", claveAdmin, RolUsuario.Admin);
    cuentas.Registrar("ana@reservas.local", "Ana Estudiante", claveEstudiante, RolUsuario.Estudiante);
    cuentas.Registrar("luis@reservas.local", "Luis Estudiante", claveEstudiante, RolUsuario.Estudiante);
}

// Muestra los detalles de cualquier error para facilitar la depuración.
app.UseDeveloperExceptionPage();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Salas}/{action=Index}/{id?}");

app.Run();
