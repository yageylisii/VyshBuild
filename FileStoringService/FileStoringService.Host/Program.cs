using FileStoringService.Host.Middleware;
using FileStoringService.Infrastructure;
using FileStoringService.Presentation.Endpoints;
using FileStoringService.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi("api", options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "ВышBuild — API хранения файлов";
    return Task.CompletedTask;
}));
builder.Services.AddInfrastructure();
builder.Services.AddUseCases();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/api.json", "ВышBuild — API хранения файлов");
});

app.MapHealthEndpoints();
app.MapFilesEndpoints();

app.Run();
