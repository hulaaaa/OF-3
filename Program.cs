using OrderFlow.Console.Data;
using OrderFlow.Console.Models;
using OrderFlow.Console.Persistence;
using OrderFlow.Console.Services;
using OrderFlow.Console.Watchers;



var customers = SampleData.Customers;
var orders    = SampleData.GetOrders();

Console.WriteLine("ZADANIE 1\n");

var repo = new OrderRepository();

await repo.SaveToJsonAsync(orders, "data/orders.json");
await repo.SaveToXmlAsync(orders, "data/orders.xml");


Console.WriteLine("\n--Round-trip JSON--");
var fromJson = await repo.LoadFromJsonAsync("data/orders.json");
Console.WriteLine($"  Oryginalne zamowienia:  {orders.Count}");
Console.WriteLine($"  Wczytane z JSON:        {fromJson.Count}");
Console.WriteLine($"  Suma oryginalna:        {orders.Sum(o => o.TotalAmount):F2} zl");
Console.WriteLine($"  Suma z JSON:            {fromJson.Sum(o => o.TotalAmount):F2} zl");
Console.WriteLine($"  Zgodnosc: {(orders.Count == fromJson.Count ? "OK" : "BLAD")}");


Console.WriteLine("\n--Round-trip XML--");
var fromXml = await repo.LoadFromXmlAsync("data/orders.xml");
Console.WriteLine($"  Wczytane z XML:         {fromXml.Count}");
Console.WriteLine($"  Suma z XML:             {fromXml.Sum(o => o.TotalAmount):F2} zl");
Console.WriteLine($"  Zgodnosc: {(orders.Count == fromXml.Count ? "OK" : "BLAD")}");


Console.WriteLine("\n--Test braku pliku--");
var empty = await repo.LoadFromJsonAsync("data/nieistniejacy.json");
Console.WriteLine($"  Wynik dla nieistniejacego pliku: {empty.Count} elementow (oczekiwano 0) {(empty.Count == 0 ? "✓" : "✗")}");


Console.WriteLine("ZADANIE 2\n");

var reportBuilder = new XmlReportBuilder(customers);


var report = reportBuilder.BuildReport(orders);
await reportBuilder.SaveReportAsync(report, "data/report.xml");


Console.WriteLine("\n--Fragment raportu XML--");
Console.WriteLine(report.ToString()[..Math.Min(600, report.ToString().Length)]);
Console.WriteLine("...");


Console.WriteLine("\n-Zamowienia powyzej progu 1000 zl-");
var highValueIds = await reportBuilder.FindHighValueOrderIdsAsync("data/report.xml", 1000m);
Console.WriteLine($"ID zamowien > 1000 zl: [{string.Join(", ", highValueIds)}]");

Console.WriteLine("\n-Zamowienia powyzej progu 500 zl-");
var above500 = await reportBuilder.FindHighValueOrderIdsAsync("data/report.xml", 500m);
Console.WriteLine($"ID zamowien > 500 zl:  [{string.Join(", ", above500)}]");


Console.WriteLine("ZADANIE 3\n");

var pipeline = new OrderPipeline();

pipeline.StatusChanged += (sender, args) =>
{
    Console.WriteLine($"Order #{args.Order.Id}: " + $"{args.OldStatus} → {args.NewStatus}");
};

using var watcher = new InboxWatcher("inbox", pipeline);
watcher.Start();

Console.WriteLine("Demo Watcher uruchomiony. Za chwile wrzuce 3 testowe pliki do inbox\n");
await Task.Delay(500);


var testOrders1 = new List<Order>
{
    new Order
    {
        Id = 101, CustomerId = 1, OrderDate = DateTime.Now.AddDays(-1),
        Status = OrderStatus.New,
        Items = new List<OrderItem>
        {
            new OrderItem { Product = SampleData.Products[0], Quantity = 1 },
            new OrderItem { Product = SampleData.Products[1], Quantity = 2 }
        }
    },
    new Order
    {
        Id = 102, CustomerId = 2, OrderDate = DateTime.Now.AddDays(-2),
        Status = OrderStatus.New,
        Items = new List<OrderItem>
        {
            new OrderItem { Product = SampleData.Products[2], Quantity = 1 }
        }
    }
};

var testOrders2 = new List<Order>
{
    new Order
    {
        Id = 201, CustomerId = 3, OrderDate = DateTime.Now.AddDays(-1),
        Status = OrderStatus.New,
        Items = new List<OrderItem>
        {
            new OrderItem { Product = SampleData.Products[3], Quantity = 3 }
        }
    }
};

var testOrdersBad = new List<Order>
{
    new Order
    {
        Id = 999, CustomerId = 1, OrderDate = DateTime.Now.AddDays(10),
        Status = OrderStatus.New,
        Items = new List<OrderItem>()
    }
};

Console.WriteLine("Wrzucam plik 1 (2 zamowienia)...");
await repo.SaveToJsonAsync(testOrders1, "inbox/batch_1.json");
await Task.Delay(3000);

Console.WriteLine("\nWrzucam plik 2 (1 zamowienie)...");
await repo.SaveToJsonAsync(testOrders2, "inbox/batch_2.json");
await Task.Delay(3000);

Console.WriteLine("\nWrzucam plik 3 (bledne zamowienie — test failed)...");
await repo.SaveToJsonAsync(testOrdersBad, "inbox/batch_bad.json");
await Task.Delay(3000);

Console.WriteLine("\nKoniec demonstracji.");
Console.WriteLine("Sprawdz foldery:");
Console.WriteLine("  inbox/processed/przetworzone pliki");
Console.WriteLine("  inbox/failed/pliki z bledami + *.error.txt");

watcher.Stop();

