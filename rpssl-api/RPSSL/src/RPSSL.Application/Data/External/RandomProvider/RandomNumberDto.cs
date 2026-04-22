using System.Text.Json.Serialization;

namespace RPSSL.Application.Data.External.RandomProvider;

public class RandomNumberDto
{
    [JsonPropertyName("random_number")]
    public int RandomNumber { get; set; }
}