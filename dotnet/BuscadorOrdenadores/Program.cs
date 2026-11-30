using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace BuscadorOrdenadores;

/// <summary>Aplicación de consola equivalente a la versión Python.</summary>
public static class Program
{
    private const string Version = "1.0.0";

    private sealed class Opciones
    {
        public string Consulta { get; set; } = "ordenador portátil";
        public bool Demo { get; set; }
        public string? Tiendas { get; set; }
        public double? MinPrecio { get; set; }
        public double? MaxPrecio { get; set; }
        public string Orden { get; set; } = "precio";
        public string Formato { get; set; } = "tabla";
        public string? Salida { get; set; }
        public double Timeout { get; set; } = 10;
        public int? MaxResultados { get; set; }
        public string? Config { get; set; }
        public bool ListarTiendas { get; set; }
        public bool Verbose { get; set; }
    }

    private sealed class ErrorTienda(string tienda, string mensaje)
    {
        public string Tienda { get; } = tienda;
        public string Mensaje { get; } = mensaje;
    }

    public static async Task<int> Main(string[] args)
    {
        if (args.Contains("--help") || args.Contains("-h"))
        {
            MostrarAyuda();
            return 0;
        }
        if (args.Contains("--version"))
        {
            Console.WriteLine($"BuscadorOrdenadores {Version}");
            return 0;
        }

        if (!IntentarAnalizar(args, out var opciones, out var errorAnalisis))
        {
            Console.Error.WriteLine(errorAnalisis);
            return 2;
        }

        var rutaConfig = opciones!.Config ?? ResolverConfig();
        if (!File.Exists(rutaConfig))
        {
            Console.Error.WriteLine($"No se encontró providers.json: {rutaConfig}");
            return 2;
        }

        var proveedores = FabricaProveedores.Cargar(rutaConfig, opciones.Demo);
        if (opciones.ListarTiendas)
        {
            foreach (var proveedor in proveedores)
                Console.WriteLine($"{proveedor.Id,-16} {proveedor.Nombre} ({proveedor.Pais})");
            return 0;
        }

        if (opciones.Tiendas is not null)
        {
            var ids = opciones.Tiendas.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var desconocidos = ids.Where(id => proveedores.All(p => p.Id != id)).ToList();
            if (desconocidos.Count > 0)
            {
                Console.Error.WriteLine($"Tienda(s) desconocida(s): {string.Join(", ", desconocidos)}");
                return 2;
            }
            proveedores = proveedores.Where(p => ids.Contains(p.Id)).ToList();
        }

        var (resultados, errores) = await BuscarAsync(proveedores, opciones);
        resultados = Ordenar(resultados, opciones.Orden);
        if (opciones.MaxResultados is not null)
            resultados = resultados.Take(opciones.MaxResultados.Value).ToList();

        var texto = opciones.Formato switch
        {
            "json" => aJson(resultados, errores),
            "csv" => aCsv(resultados),
            _ => aTabla(resultados)
        };

        if (opciones.Salida is not null)
        {
            await File.WriteAllTextAsync(opciones.Salida, texto, Encoding.UTF8);
            Console.Error.WriteLine($"Guardado {resultados.Count} resultado(s) en {opciones.Salida}");
        }
        else
        {
            Console.WriteLine(texto);
        }

        if (opciones.Verbose)
            foreach (var e in errores)
                Console.Error.WriteLine($"Aviso: {e.Tienda}: {e.Mensaje}");

        return 0;
    }

    private static async Task<(List<Resultado>, List<ErrorTienda>)> BuscarAsync(
        List<Proveedor> proveedores, Opciones opciones)
    {
        var resultados = new List<Resultado>();
        var errores = new List<ErrorTienda>();
        var timeout = TimeSpan.FromSeconds(opciones.Timeout);

        foreach (var proveedor in proveedores)
        {
            try
            {
                resultados.AddRange(await proveedor.BuscarAsync(opciones.Consulta, timeout));
            }
            catch (Exception ex)
            {
                errores.Add(new ErrorTienda(proveedor.Nombre, ex.Message));
            }
        }

        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var filtrados = new List<Resultado>();
        foreach (var r in resultados)
        {
            var clave = string.IsNullOrEmpty(r.Url) ? r.Titulo : r.Url;
            if (!vistos.Add(clave))
                continue;
            if (opciones.MinPrecio is not null && (r.Precio is null || r.Precio < opciones.MinPrecio))
                continue;
            if (opciones.MaxPrecio is not null && (r.Precio is null || r.Precio > opciones.MaxPrecio))
                continue;
            filtrados.Add(r);
        }
        return (filtrados, errores);
    }

    private static List<Resultado> Ordenar(List<Resultado> resultados, string criterio) => criterio switch
    {
        "tienda" => resultados.OrderBy(r => r.Tienda, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.Titulo, StringComparer.OrdinalIgnoreCase).ToList(),
        "titulo" => resultados.OrderBy(r => r.Titulo, StringComparer.OrdinalIgnoreCase).ToList(),
        _ => resultados.OrderBy(r => r.Precio is null).ThenBy(r => r.Precio ?? 0).ToList()
    };

    private static string aTabla(List<Resultado> resultados)
    {
        if (resultados.Count == 0)
            return "Sin resultados.";

        string[] cabeceras = ["Tienda", "Producto", "Precio", "Enlace"];
        var filas = resultados.Select(r => new[]
        {
            r.Tienda, r.Titulo, r.PrecioTexto, r.Url
        }).ToList();
        var anchos = cabeceras.Select((h, i) => Math.Min(60,
            Math.Max(h.Length, filas.Max(f => f[i].Length)))).ToArray();

        string Render(string[] fila) => string.Join(" | ",
            fila.Select((texto, i) => texto.Length > anchos[i]
                ? texto[..anchos[i]]
                : texto.PadRight(anchos[i])));

        var separador = string.Join("-+-", anchos.Select(a => new string('-', a)));
        return string.Join(Environment.NewLine,
            new[] { Render(cabeceras), separador }.Concat(filas.Select(Render)));
    }

    private static string aCsv(List<Resultado> resultados)
    {
        var texto = new StringBuilder("tienda,titulo,precio,moneda,url,pais\n");
        foreach (var r in resultados)
        {
            string Escapar(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
            texto.Append(Escapar(r.Tienda)).Append(',')
                  .Append(Escapar(r.Titulo)).Append(',')
                  .Append(r.Precio?.ToString(CultureInfo.InvariantCulture) ?? "").Append(',')
                  .Append(Escapar(r.Moneda)).Append(',')
                  .Append(Escapar(r.Url)).Append(',')
                  .Append(Escapar(r.Pais)).Append('\n');
        }
        return texto.ToString();
    }

    private static string aJson(List<Resultado> resultados, List<ErrorTienda> errores)
    {
        var datos = new
        {
            version = Version,
            resultados = resultados.Select(r => new
            {
                tienda = r.Tienda, titulo = r.Titulo, precio = r.Precio,
                moneda = r.Moneda, url = r.Url, pais = r.Pais
            }),
            errores = errores.Select(e => new { tienda = e.Tienda, error = e.Mensaje })
        };
        return JsonSerializer.Serialize(datos, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }

    private static string ResolverConfig()
    {
        var variable = Environment.GetEnvironmentVariable("BUSCADOR_CONFIG");
        if (!string.IsNullOrWhiteSpace(variable))
            return variable;

        var candidatos = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "providers.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "providers.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "python", "providers.json")
        };
        var directorio = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directorio?.Parent is not null)
        {
            candidatos.Add(Path.Combine(directorio.Parent.FullName, "python", "providers.json"));
            directorio = directorio.Parent;
        }
        return candidatos.FirstOrDefault(File.Exists) ?? candidatos[0];
    }

    private static bool IntentarAnalizar(string[] args, out Opciones? opciones, out string error)
    {
        var o = new Opciones();
        opciones = o;
        error = "";

        string? consulta = o.Consulta, orden = o.Orden, formato = o.Formato;
        string? tiendas = null, salida = null, config = null;

        for (int i = 0; i < args.Length; i++)
        {
            stringValor(args, ref i, "-q", "--query", ref consulta);
            stringValor(args, ref i, "--tiendas", null, ref tiendas);
            stringValor(args, ref i, "--orden", null, ref orden);
            stringValor(args, ref i, "--formato", null, ref formato);
            stringValor(args, ref i, "-o", "--salida", ref salida);
            stringValor(args, ref i, "--config", null, ref config);

            switch (args[i])
            {
                case "--demo": o.Demo = true; break;
                case "--listar-tiendas": o.ListarTiendas = true; break;
                case "-v":
                case "--verbose": o.Verbose = true; break;
                case "--min-precio":
                    if (!Numero(args, ref i, out var min)) return Fallar("Valor inválido para --min-precio", out error);
                    o.MinPrecio = min; break;
                case "--max-precio":
                    if (!Numero(args, ref i, out var max)) return Fallar("Valor inválido para --max-precio", out error);
                    o.MaxPrecio = max; break;
                case "--timeout":
                    if (!Numero(args, ref i, out var tiempo)) return Fallar("Valor inválido para --timeout", out error);
                    o.Timeout = tiempo; break;
                case "--max-resultados":
                    if (!Numero(args, ref i, out var n)) return Fallar("Valor inválido para --max-resultados", out error);
                    o.MaxResultados = (int)n; break;
            }
        }

        o.Consulta = consulta ?? o.Consulta;
        o.Tiendas = tiendas;
        o.Orden = orden ?? o.Orden;
        o.Formato = formato ?? o.Formato;
        o.Salida = salida;
        o.Config = config;
        return true;
    }

    private static bool Fallar(string mensaje, out string error)
    {
        error = mensaje;
        return false;
    }

    private static bool Numero(string[] args, ref int i, out double valor)
    {
        valor = 0;
        return i + 1 < args.Length && double.TryParse(args[++i], NumberStyles.Float,
            CultureInfo.InvariantCulture, out valor);
    }

    private static void stringValor(string[] args, ref int i, string corto, string? largo, ref string? destino)
    {
        if (args[i] == corto || (largo is not null && args[i] == largo))
            if (i + 1 < args.Length)
                destino = args[++i];
    }

    private static void MostrarAyuda()
    {
        Console.WriteLine("""
            Buscador de ordenadores en tiendas, supermercados e hipermercados

            Uso:
              BuscadorOrdenadores [opciones]

            Opciones:
              -q, --query TEXTO        Texto a buscar (por defecto: "ordenador portátil")
              --demo                   Usa el catálogo local, sin acceso a red
              --tiendas IDS            Ids separados por comas; por defecto, todas
              --min-precio N           Precio mínimo
              --max-precio N           Precio máximo
              --orden precio|tienda|titulo
              --formato tabla|json|csv
              -o, --salida ARCHIVO     Escribe en un archivo en vez de la consola
              --timeout SEGUNDOS       Segundos por petición (por defecto: 10)
              --max-resultados N       Limita el número de resultados
              --config RUTA            Ruta a providers.json
              --listar-tiendas         Muestra las tiendas configuradas
              -v, --verbose            Muestra los errores por tienda
              --version                Muestra la versión
              -h, --help               Muestra esta ayuda
            """);
    }
}
