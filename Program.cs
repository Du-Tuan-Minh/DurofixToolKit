using DurofixToolKit.Api.Extentions;
using DurofixToolKit.Api.Realtime;
using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Implementations;
using DurofixToolKit.Infrastructure;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(
    builder.Configuration["Api:Urls"] ?? "http://127.0.0.1:5078");

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ToolApiExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();
builder.Services.AddSignalR();

builder.Services.AddSingleton<IToolEventPublisher, SignalRToolEventPublisher>();
builder.Services.AddScoped<IToolApplicationService, ToolApplicationService>();
builder.Services.AddInfrastructure(builder.Configuration);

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