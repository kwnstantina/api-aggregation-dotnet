using System.ComponentModel.DataAnnotations;
namespace ApiAggregator.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    [Required]
    public string Issuer { get; set; } = "ApiAggregator";
    [Required]
    public string Audience { get; set; } = "ApiAggregator.Clients";

    [Required, MinLength(32)]
    public string SigningKey { get; set; } = "";
    [Range(1, 1440)]
    public int ExpiryMinutes { get; set; } = 60;

    [Required]
    public string DemoUser { get; set; } = "demo";
    [Required]
    public string DemoPassword { get; set; } = "";
}