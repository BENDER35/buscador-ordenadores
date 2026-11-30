using System.Text.Json.Serialization;

namespace BuscadorOrdenadores;

/// <summary>Un ordenador encontrado en una tienda.</summary>
public sealed record Resultado(
    string Tienda,
    string Titulo,
    double? Precio,
    string Moneda,
    string Url,
    string Pais)
{
    public string PrecioTexto => Precio is null
        ? "—"
        : $"{Precio.Value:N2} {Moneda}";
}

/// <summary>Configuración de una tienda, compartida con la versión Python.</summary>
public sealed class TiendaConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = "";

    [JsonPropertyName("pais")]
    public string Pais { get; set; } = "";

    [JsonPropertyName("moneda")]
    public string Moneda { get; set; } = "EUR";

    [JsonPropertyName("idioma")]
    public string Idioma { get; set; } = "es-ES,es;q=0.9";

    [JsonPropertyName("url")]
    public string Url { get; set; } = "";

    [JsonPropertyName("patron_item")]
    public string PatronItem { get; set; } = "";

    [JsonPropertyName("user_agent")]
    public string UserAgent { get; set; } = UserAgentPorDefecto;

    [JsonPropertyName("headers")]
    public Dictionary<string, string>? Headers { get; set; }

    public const string UserAgentPorDefecto =
        "Mozilla/5.0 (compatible; BuscadorOrdenadores/1.0)";
}

/// <summary>Contenedor del archivo providers.json.</summary>
public sealed class ConfiguracionTiendas
{
    [JsonPropertyName("tiendas")]
    public List<TiendaConfig> Tiendas { get; set; } = new();
}
