using ApiGateway.Host.Middleware;
using ApiGateway.Infrastructure;
using ApiGateway.Presentation.Endpoints;
using ApiGateway.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi("api", options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "ВышBuild — API шлюза";
    return Task.CompletedTask;
}));
builder.Services.AddInfrastructure();
builder.Services.AddUseCases();

var app = builder.Build();

app.UseMiddleware<GatewayExceptionMiddleware>();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/api.json", "ВышBuild — API шлюза");
});

app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.MapGatewayHealthEndpoints();
app.MapGatewaySubmissionsEndpoints();
app.MapGatewayReportsEndpoints();
app.MapGatewayAssignmentsEndpoints();
app.MapGatewayFilesEndpoints();

app.Run();
