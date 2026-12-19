using DurofixToolKit.Api.Realtime;
using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Implementations;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Diagnostics;
using DurofixToolKit.Infrastructure.Sessions;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(
    builder.Configuration["Api:Urls"] ?? "http://127.0.0.1:5078");

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();

//builder.Services.AddSingleton<ISettingsService>(_ => new JsonSettingsService(settingsPath));
builder.Services.AddSingleton<IDiagnosticLogService, FileDiagnosticLogService>();
builder.Services.AddSingleton<IToolSessionFactory, ToolSessionFactory>();
builder.Services.AddSingleton<IToolSessionManager, ToolSessionManager>();
builder.Services.AddScoped<IToolApplicationService, ToolApplicationService>();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();
app.MapHub<ToolEventsHub>("/hubs/tool-events");

app.Run();