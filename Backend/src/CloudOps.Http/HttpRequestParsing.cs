using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace CloudOps.Http;

/// <summary>
/// Shared Functions request parsing for JSON bodies and required paging query values.
/// </summary>
public static class HttpRequestParsing
{
    // Largest valid payload (several 4000-character fields) is far below this.
    public const long MaxJsonBodyBytes = 256 * 1024;

    public static async Task<T?> ReadJsonAsync<T>(HttpRequest request, CancellationToken cancellationToken)
        where T : class
    {
        if (request.ContentLength is > MaxJsonBodyBytes)
        {
            return null;
        }

        try
        {
            if (request.ContentLength is not null)
            {
                return await request.ReadFromJsonAsync<T>(cancellationToken);
            }

            // Enforce the body size limit even when Transfer-Encoding: chunked omits Content-Length.
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxJsonBodyBytes)
                {
                    return null;
                }

                buffer.Write(chunk, 0, read);
            }

            if (buffer.Length == 0)
            {
                return null;
            }

            buffer.Position = 0;
            return await JsonSerializer.DeserializeAsync<T>(buffer, JsonSerializerOptions.Web, cancellationToken);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static string? ReadOptionalStatus(HttpRequest request)
    {
        var status = request.Query["status"].ToString();
        return string.IsNullOrWhiteSpace(status) ? null : status;
    }

    public static bool TryReadPaging(HttpRequest request, out int pageNumber, out int pageSize)
    {
        pageNumber = 0;
        pageSize = 0;
        return TryReadRequiredInt(request, "pageNumber", out pageNumber) &&
            TryReadRequiredInt(request, "pageSize", out pageSize);
    }

    public static bool TryReadRequiredInt(HttpRequest request, string name, out int value)
    {
        value = 0;
        return request.Query.TryGetValue(name, out var raw) &&
            int.TryParse(raw.ToString(), out value);
    }
}
