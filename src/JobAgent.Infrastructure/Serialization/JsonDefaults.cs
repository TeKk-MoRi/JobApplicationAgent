using System.Text.Json;
using System.Text.Json.Serialization;

namespace JobAgent.Infrastructure.Serialization;

internal static class JsonDefaults
{
    internal static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
}
