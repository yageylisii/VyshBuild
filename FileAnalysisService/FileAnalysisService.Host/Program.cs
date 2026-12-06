using FileAnalysisService.Host.Middleware;
using FileAnalysisService.Infrastructure;
using FileAnalysisService.Presentation.Endpoints;
using FileAnalysisService.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi("api", options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "ВышBuild — API анализа";
    return Task.CompletedTask;
}));
builder.Services.AddInfrastructure();
builder.Services.AddUseCases();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/api.json", "ВышBuild — API анализа");
});

app.MapHealthEndpoints();
app.MapSubmissionsEndpoints();
app.MapReportsEndpoints();
app.MapAssignmentsEndpoints();

app.Run();
