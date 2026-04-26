using System.Text.Json;
using System.Text.Encodings.Web;
using System.Xml.Serialization;
using OrderFlow.Console.Models;

namespace OrderFlow.Console.Persistence;


[XmlRoot("orders")]
public class OrderListWrapper
{
    [XmlElement("order")]
    public List<Order> Orders { get; set; } = new();
}

public class OrderRepository
{
    private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };


    public async Task SaveToJsonAsync(IEnumerable<Order> orders, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, orders.ToList(), _jsonOptions);

        System.Console.WriteLine($"[JSON] Zapisano {orders.Count()} zamowien -> {path}");
    }

    public async Task<List<Order>> LoadFromJsonAsync(string path)
    {
        if (!File.Exists(path))
        {
            System.Console.WriteLine($"[JSON] Brak pliku {path} — zwracam pusta liste");
            return new List<Order>();
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var result = await JsonSerializer.DeserializeAsync<List<Order>>(stream, _jsonOptions);
            System.Console.WriteLine($"[JSON] Wczytano {result?.Count ?? 0} zamowien z {path}");
            return result ?? new List<Order>();
        }
        catch (IOException ex)
        {
            System.Console.WriteLine($"[JSON] Blad odczytu: {ex.Message}");
            throw;
        }
    }



    public async Task SaveToXmlAsync(IEnumerable<Order> orders, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var wrapper = new OrderListWrapper { Orders = orders.ToList() };
        var serializer = new XmlSerializer(typeof(OrderListWrapper));

        await using var stream = File.Create(path);
        using var writer = new StreamWriter(stream);


        await Task.Run(() => serializer.Serialize(writer, wrapper));

        System.Console.WriteLine($"[XML] Zapisano {orders.Count()} zamowien -> {path}");
    }

    public async Task<List<Order>> LoadFromXmlAsync(string path)
    {
        if (!File.Exists(path))
        {
            System.Console.WriteLine($"[XML] Brak pliku {path} — zwracam pusta liste");
            return new List<Order>();
        }

        try
        {
            var serializer = new XmlSerializer(typeof(OrderListWrapper));

            await using var stream = File.OpenRead(path);
            using var reader = new StreamReader(stream);

            var wrapper = await Task.Run(() => (OrderListWrapper?)serializer.Deserialize(reader));
            var result = wrapper?.Orders ?? new List<Order>();

            System.Console.WriteLine($"[XML] Wczytano {result.Count} zamowien z {path}");
            return result;
        }
        catch (IOException ex)
        {
            System.Console.WriteLine($"[XML] Blad odczytu: {ex.Message}");
            throw;
        }
    }
}
