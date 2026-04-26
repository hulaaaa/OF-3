using System.Xml.Linq;
using OrderFlow.Console.Data;
using OrderFlow.Console.Models;

namespace OrderFlow.Console.Persistence;

public class XmlReportBuilder
{
    private readonly List<Customer> _customers;

    public XmlReportBuilder(List<Customer> customers)
    {
        _customers = customers;
    }


    public XDocument BuildReport(IEnumerable<Order> orders)
    {
        var orderList = orders.ToList();


        var byStatus = orderList
            .GroupBy(o => o.Status)
            .Select(g => new
            {
                Name    = g.Key.ToString(),
                Count   = g.Count(),
                Revenue = g.Sum(o => o.TotalAmount)
            })
            .OrderByDescending(x => x.Revenue);

        var byCustomer = orderList
            .GroupBy(o => o.CustomerId)
            .Select(g =>
            {
                var customer = _customers.FirstOrDefault(c => c.Id == g.Key);
                return new
                {
                    Id         = g.Key,
                    Name       = customer?.Name ?? $"Customer#{g.Key}",
                    IsVip      = customer?.IsVip ?? false,
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    Orders     = g.ToList()
                };
            })
            .OrderByDescending(x => x.TotalSpent);


        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("report",
                new XAttribute("generated", DateTime.Now.ToString("s")),

                new XElement("summary",
                    new XAttribute("totalOrders",  orderList.Count),
                    new XAttribute("totalRevenue", orderList.Sum(o => o.TotalAmount).ToString("F2"))
                ),

                new XElement("byStatus",
                    from s in byStatus
                    select new XElement("status",
                        new XAttribute("name",    s.Name),
                        new XAttribute("count",   s.Count),
                        new XAttribute("revenue", s.Revenue.ToString("F2"))
                    )
                ),

                new XElement("byCustomer",
                    from c in byCustomer
                    select new XElement("customer",
                        new XAttribute("id",    c.Id),
                        new XAttribute("name",  c.Name),
                        new XAttribute("isVip", c.IsVip.ToString().ToLower()),
                        new XElement("orderCount", c.OrderCount),
                        new XElement("totalSpent", c.TotalSpent.ToString("F2")),
                        new XElement("orders",
                            from o in c.Orders
                            select new XElement("orderRef",
                                new XAttribute("id",    o.Id),
                                new XAttribute("total", o.TotalAmount.ToString("F2"))
                            )
                        )
                    )
                )
            )
        );

        return doc;
    }


    public async Task SaveReportAsync(XDocument report, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await Task.Run(() => report.Save(path));
        System.Console.WriteLine($"[Report] Zapisano raport -> {path}");
    }

    public async Task<IEnumerable<int>> FindHighValueOrderIdsAsync(string reportPath, decimal threshold)
    {
        if (!File.Exists(reportPath))
        {
            System.Console.WriteLine($"[Report] Brak pliku {reportPath}");
            return Enumerable.Empty<int>();
        }

        var doc = await Task.Run(() => XDocument.Load(reportPath));


        var ids = from orderRef in doc.Descendants("orderRef")
                  let total = (decimal)orderRef.Attribute("total")!
                  where total > threshold
                  select (int)orderRef.Attribute("id")!;

        return ids.Distinct().OrderBy(x => x).ToList();
    }
}
