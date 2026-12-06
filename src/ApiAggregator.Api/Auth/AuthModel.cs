namespace ApiAggregator.Api.Auth;
public sealed record LoginRequest(string Username, string Password);
public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt);