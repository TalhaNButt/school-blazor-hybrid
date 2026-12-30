namespace MyHybridApp2.Services;

public sealed record KeycloakClientOptions(Uri Authority, string ClientId, string RedirectUri);
