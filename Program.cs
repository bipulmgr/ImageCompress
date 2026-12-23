using ImageCompressApi.Endpoints;
using ImageCompressApi.Services;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PDF & Image Tools API",
        Version = "v1",
        Description = "Comprehensive PDF and image processing API"
    });
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddSingleton<PdfService>();
builder.Services.AddSingleton<ImageCompressionService>();

var app = builder.Build();

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "PDF & Image Tools API v1"));
}

app.UseStaticFiles();

app.MapPdfEndpoints();
app.MapImageEndpoints();

app.Run();
