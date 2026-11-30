using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BuscadorOrdenadores;

/// <summary>Interfaz común para todas las tiendas.</summary>
public abstract class Proveedor
{
    protected Proveedor(TiendaConfig config)
    {
        Id = config.Id;
        Nombre = string.IsNullOrWhiteSpace(config.Nombre) ? config.Id : config.Nombre;
        Pais = config.Pais;
        Config = config;
    }

    public string Id { get; }
    public string Nombre { get; }
    public string Pais { get; }
    protected TiendaConfig Config { get; }

    public abstract Task<List<Resultado>> BuscarAsync(
        string consulta, TimeSpan timeout, CancellationToken cancellationToken = default);
}

/// <summary>Catálogo local de ejemplo: funciona sin conexión.</summary>
public sealed class ProveedorDemo : Proveedor
{
    private static readonly (string Titulo, string Moneda, double Precio, string Url)[] Catalogo =
    [
        ("Portátil MediaBook 14\" Ryzen 5 16 GB 512 GB SSD", "EUR", 649.90, "https://ejemplo.es/mediamarkt/portatil-mediabook-14"),
        ("Ordenador sobremesa MediaBook i5 16 GB 1 TB", "EUR", 799.00, "https://ejemplo.es/mediamarkt/sobremesa-i5"),
        ("Portátil gamer RTX 4060 16 GB", "EUR", 1199.00, "https://ejemplo.es/mediamarkt/portatil-gamer"),
        ("Ordenador portátil Carrefour 15,6\" 8 GB 256 GB", "EUR", 429.00, "https://ejemplo.es/carrefour/portatil-156"),
        ("PC sobremesa Carrefour Ryzen 3 8 GB", "EUR", 499.95, "https://ejemplo.es/carrefour/pc-ryzen3"),
        ("Portátil ultraligero 13\" 16 GB 512 GB", "EUR", 899.00, "https://ejemplo.es/carrefour/ultraligero"),
        ("Portátil PcComponentes 14\" Core Ultra 5", "EUR", 749.00, "https://ejemplo.es/pccomponentes/portatil-core-ultra"),
        ("PC gaming PcComponentes RTX 4070 32 GB", "EUR", 1599.00, "https://ejemplo.es/pccomponentes/pc-gaming"),
        ("Mini PC PcComponentes N100 16 GB", "EUR", 289.90, "https://ejemplo.es/pccomponentes/mini-pc"),
        ("Portátil El Corte Inglés 15,6\" 16 GB", "EUR", 699.00, "https://ejemplo.es/elcorteingles/portatil-156"),
        ("Ordenador todo en uno 24\" i5", "EUR", 849.00, "https://ejemplo.es/elcorteingles/ordenador-aio"),
        ("Portátil Amazon Basics 15,6\" 8 GB", "EUR", 389.99, "https://ejemplo.es/amazon/portatil-basics"),
        ("Ordenador de sobremesa Amazon Ryzen 7", "EUR", 699.00, "https://ejemplo.es/amazon/sobremesa-ryzen7"),
        ("Laptop Walmart 14\" Intel Core i5 8 GB", "USD", 529.00, "https://ejemplo.es/walmart/laptop-i5"),
        ("Desktop Walmart AMD Ryzen 5 16 GB", "USD", 599.00, "https://ejemplo.es/walmart/desktop-ryzen5"),
        ("Laptop BestBuy 15\" Core i7 16 GB", "USD", 749.99, "https://ejemplo.es/bestbuy/laptop-i7"),
        ("Gaming desktop BestBuy RTX 4060", "USD", 1299.00, "https://ejemplo.es/bestbuy/gaming-desktop"),
    ];

    private static readonly string[] PalabrasClave =
        ["portatil", "ordenador", "laptop", "pc", "sobremesa", "mini", "gaming", "ultraligero", "todo", "desktop"];

    public ProveedorDemo(TiendaConfig config) : base(config) { }

    public override Task<List<Resultado>> BuscarAsync(
        string consulta, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var terminos = Regex.Split(consulta.ToLowerInvariant(), @"\W+")
            .Where(t => t.Length > 0)
            .ToHashSet();
        if (terminos.Count == 0)
            terminos = PalabrasClave.ToHashSet();

        var resultados = Catalogo
            .Where(item => item.Url.Split('/')[3] == Id)
            .Where(item => terminos.Any(t => item.Titulo.ToLowerInvariant().Contains(t)
                                             || PalabrasClave.Contains(t)))
            .Select(item => new Resultado(Nombre, item.Titulo, item.Precio, item.Moneda, item.Url, Pais))
            .ToList();

        return Task.FromResult(resultados);
    }
}

/// <summary>Proveedor genérico: plantilla de URL + expresión regular configurable.</summary>
public sealed class ProveedorHtml : Proveedor
{
    private static readonly HttpClient Cliente = CrearCliente();

    public ProveedorHtml(TiendaConfig config) : base(config) { }

    private static HttpClient CrearCliente()
    {
        var cliente = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(TiendaConfig.UserAgentPorDefecto);
        return cliente;
    }

    public override async Task<List<Resultado>> BuscarAsync(
        string consulta, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(Config.Url))
            throw new InvalidOperationException("El proveedor no define 'url'.");
        if (string.IsNullOrWhiteSpace(Config.PatronItem))
            throw new InvalidOperationException("El proveedor no define 'patron_item'.");

        var url = Config.Url.Replace("{query}", Uri.EscapeDataString(consulta));
        using var fuente = new CancellationTokenSource(timeout);
        using var vinculado = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, fuente.Token);

        using var peticion = new HttpRequestMessage(HttpMethod.Get, url);
        peticion.Headers.TryAddWithoutValidation("Accept-Language", Config.Idioma);
        foreach (var (clave, valor) in Config.Headers ?? new Dictionary<string, string>())
            peticion.Headers.TryAddWithoutValidation(clave, valor);

        using var respuesta = await Cliente.SendAsync(peticion, vinculado.Token);
        respuesta.EnsureSuccessStatusCode();
        var cuerpo = await respuesta.Content.ReadAsStringAsync(vinculado.Token);

        var expresion = new Regex(Config.PatronItem,
            RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(2));

        var resultados = new List<Resultado>();
        foreach (Match coincidencia in expresion.Matches(cuerpo))
        {
            var titulo = Limpiar(coincidencia.Groups["titulo"].Value);
            if (titulo.Length == 0)
                continue;

            var enlace = WebUtility.HtmlDecode(coincidencia.Groups["url"].Value.Trim());
            if (!string.IsNullOrEmpty(enlace) && enlace.StartsWith('/'))
                enlace = new Uri(new Uri(url), enlace).ToString();

            resultados.Add(new Resultado(
                Nombre,
                titulo,
                NormalizarPrecio(coincidencia.Groups["precio"].Value),
                Config.Moneda,
                enlace,
                Pais));
        }
        return resultados;
    }

    private static string Limpiar(string texto) =>
        WebUtility.HtmlDecode(Regex.Replace(texto, "<[^>]+>", "")).Trim();

    internal static double? NormalizarPrecio(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;
        var limpio = Regex.Replace(texto, @"[^\d.,]", "");
        if (limpio.Length == 0)
            return null;

        bool coma = limpio.Contains(','), punto = limpio.Contains('.');
        if (coma && punto)
        {
            char decimalChar = limpio.LastIndexOf(',') > limpio.LastIndexOf('.') ? ',' : '.';
            char milesChar = decimalChar == ',' ? '.' : ',';
            limpio = limpio.Replace(milesChar.ToString(), "").Replace(decimalChar, '.');
        }
        else if (coma || punto)
        {
            char separador = coma ? ',' : '.';
            var partes = limpio.Split(separador);
            limpio = partes[^1].Length <= 2
                ? string.Concat(partes[..^1]) + "." + partes[^1]
                : limpio.Replace(separador.ToString(), "");
        }

        return double.TryParse(limpio, NumberStyles.Float, CultureInfo.InvariantCulture, out var precio)
            ? precio
            : null;
    }
}

/// <summary>Carga providers.json y crea los proveedores según el modo.</summary>
public static class FabricaProveedores
{
    public static List<Proveedor> Cargar(string ruta, bool demo)
    {
        var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var configuracion = JsonSerializer.Deserialize<ConfiguracionTiendas>(
            File.ReadAllText(ruta), opciones) ?? new ConfiguracionTiendas();

        return configuracion.Tiendas.Select(t => demo
                ? (Proveedor)new ProveedorDemo(t)
                : new ProveedorHtml(t))
            .ToList();
    }
}
