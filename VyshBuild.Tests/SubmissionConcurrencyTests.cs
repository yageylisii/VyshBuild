using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApiGateway.UseCases.Contracts;
using ApiGateway.UseCases.Submissions.SubmitHomework;

namespace VyshBuild.Tests;

public sealed class SubmissionConcurrencyTests
{
    [GatewayFact]
    public async Task ParallelSubmissions_AssignDifferentAttemptNumbersRegardlessOfNameCase()
    {
        using var client = new HttpClient { BaseAddress = GatewayFactAttribute.ReadGatewayAddress() };
        var assignmentId = $"concurrency-{Guid.NewGuid():N}";
        var archive = CreateArchive();

        var requests = Enumerable.Range(0, 8).Select(index => SubmitAsync(
            client, assignmentId, index % 2 == 0 ? "Иван Иванов" : "ИВАН ИВАНОВ", archive));
        var attempts = await Task.WhenAll(requests);

        Assert.Equal(Enumerable.Range(1, 8), attempts.Order());
        var latest = await client.GetFromJsonAsync<GatewayAssignmentReportsDto>(
            $"/assignments/{assignmentId}/reports?latestOnly=true");
        Assert.NotNull(latest);
        Assert.Equal(8, Assert.Single(latest.Reports).AttemptNumber);
    }

    private static async Task<int> SubmitAsync(HttpClient client, string assignmentId, string student, byte[] archive)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(student), "studentName");
        form.Add(new StringContent(assignmentId), "assignmentId");
        var file = new ByteArrayContent(archive);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        form.Add(file, "file", "work.zip");

        using var response = await client.PostAsync("/submissions", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SubmitHomeworkResponse>();
        Assert.NotNull(result);
        Assert.True(result.Submission.IsSuccess);
        return result.Submission.AttemptNumber;
    }

    private static byte[] CreateArchive()
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = new StreamWriter(archive.CreateEntry("main.py").Open());
            entry.WriteLine("print('VyshBuild')");
        }

        return stream.ToArray();
    }
}

internal sealed class GatewayFactAttribute : FactAttribute
{
    public GatewayFactAttribute()
    {
        if (ReadGatewayAddress() is null)
            Skip = "Set VYSHBUILD_GATEWAY_URL to run against a running Compose stack.";
    }

    internal static Uri? ReadGatewayAddress()
    {
        var url = Environment.GetEnvironmentVariable("VYSHBUILD_GATEWAY_URL");
        return string.IsNullOrWhiteSpace(url) ? null : new Uri(url, UriKind.Absolute);
    }
}
