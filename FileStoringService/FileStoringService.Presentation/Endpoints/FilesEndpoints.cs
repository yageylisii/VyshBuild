using FileStoringService.UseCases.Files.DownloadFile;
using FileStoringService.UseCases.Files.GetFileMetadata;
using FileStoringService.UseCases.Files.UploadFile;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FileStoringService.Presentation.Endpoints;

public static class FilesEndpoints
{
    public static WebApplication MapFilesEndpoints(this WebApplication app)
    {
        app.MapGroup("/files")
            .WithTags("Файлы")
            .MapUploadFile()
            .MapGetFileMetadata()
            .MapDownloadFile();

        return app;
    }

    private static RouteGroupBuilder MapUploadFile(this RouteGroupBuilder group)
    {
        group.MapPost("", async (
                IFormFile? file,
                IUploadFileRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (file is null)
                {
                    return Results.BadRequest(new
                    {
                        error = "BadRequest",
                        message = "Необходимо приложить файл в поле 'file'."
                    });
                }

                await using var stream = file.OpenReadStream();
                var response = await handler.HandleAsync(
                    new UploadFileRequest(stream, file.FileName, file.ContentType),
                    cancellationToken);

                return Results.Created($"/files/{response.ArtifactId}", response);
            })
            .DisableAntiforgery()
            .Produces<UploadFileResponse>(StatusCodes.Status201Created)
            .WithName("UploadFile")
            .WithSummary("Загрузить файл работы")
            .WithDescription("Сохраняет файл на диске, а сведения о нём — в PostgreSQL");

        return group;
    }

    private static RouteGroupBuilder MapGetFileMetadata(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", async (
                Guid id,
                IGetFileMetadataRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(new GetFileMetadataRequest(id), cancellationToken);

                return response is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Файл '{id}' не найден." })
                    : Results.Ok(response);
            })
            .Produces<GetFileMetadataResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetFileMetadata")
            .WithSummary("Получить сведения о файле по идентификатору")
            .WithDescription("Возвращает имя, размер, хеш SHA-256 и время загрузки файла");

        return group;
    }

    private static RouteGroupBuilder MapDownloadFile(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}/download", async (
                Guid id,
                IDownloadFileRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(new DownloadFileRequest(id), cancellationToken);

                return response is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Файл '{id}' не найден." })
                    : Results.File(response.Content, response.ContentType, response.FileName);
            })
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DownloadFile")
            .WithSummary("Скачать файл по идентификатору")
            .WithDescription("Возвращает содержимое сохранённого файла");

        return group;
    }
}
