using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ApiGateway.Presentation.Endpoints;

public static class GatewayFilesEndpoints
{
    public static WebApplication MapGatewayFilesEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/files")
            .WithTags("Файлы");

        group.MapGet("/{id:guid}", async (
                Guid id,
                IFileStoringGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var metadata = await client.GetFileMetadataAsync(id, cancellationToken);
                return metadata is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Артефакт '{id}' не найден." })
                    : Results.Ok(metadata);
            })
            .Produces<StoredArtifactDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayGetFileMetadata")
            .WithSummary("Получить сведения о сохранённом файле по идентификатору");

        group.MapGet("/{id:guid}/download", async (
                Guid id,
                IFileStoringGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var download = await client.DownloadFileAsync(id, cancellationToken);
                return download is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Артефакт '{id}' не найден." })
                    : Results.File(download.Content, download.ContentType, download.FileName);
            })
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayDownloadFile")
            .WithSummary("Скачать сохранённый файл по идентификатору");

        return app;
    }
}
