using System.Text.Json.Serialization;
using RPSSL.Core.Enums;
using RPSSL.Core.Helpers;

namespace RPSSL.Infrastructure.Models.Game.Choices.DTOs;

public class ChoiceDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    public static ChoiceDto FromChoiceId(int number)
    {
        if (!Enum.IsDefined(typeof(Move), number))
        {
            throw new ArgumentException($"Invalid random choice number: {number}");
        }
        
        var move = (Move)number;
        if (!move.TryGetDescription(out var enumDescription))
        {
            throw new ArgumentException($"Invalid random choice number: {number}");
        }

        return new ChoiceDto
        {
            Id = number,
            Name = enumDescription,
        };
    }
}