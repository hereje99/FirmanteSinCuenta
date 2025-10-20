using FirmanteSinCuenta.Core.Services;
using FirmanteSinCuenta.Core.Storage;

var builder = WebApplication.CreateBuilder(args);

// Configuración de servicios
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();
builder.Services.AddOptions();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options =>
{
    options.AddPolicy("CORSPolicy", builder =>
        builder
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .SetIsOriginAllowed(_ => true));
});

builder.Services.AddSwaggerGen();

// Inyección de dependencias
builder.Services.AddSingleton<TempDocumentStore>();
builder.Services.AddScoped<PdfService>();
builder.Services.AddScoped<FirmaService>();

var app = builder.Build();

// Middlewares
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("CORSPolicy"); // ? mover aquí

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers(); // ? quitar RequireAuthorization (si no todas tus rutas deben ir autenticadas)

app.Run();
