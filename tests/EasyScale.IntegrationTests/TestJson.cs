using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EasyScale.IntegrationTests;

internal static class TestJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(Options);

        return value ?? throw new InvalidOperationException("The response body could not be deserialized.");
    }

    public static Task<ProblemResponse> ReadProblemAsync(HttpResponseMessage response) =>
        ReadAsync<ProblemResponse>(response);
}
