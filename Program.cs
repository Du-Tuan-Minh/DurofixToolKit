using DurofixToolKit.Api.Realtime;
using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Implementations;
using DurofixToolKit.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(
    builder.Configuration["Api:Urls"] ?? "http://127.0.0.1:5078");

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();

builder.Services.AddScoped<IToolApplicationService, ToolApplicationService>();
builder.Services.AddInfrastructure(builder.Configuration);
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