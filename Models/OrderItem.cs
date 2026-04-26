using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace OrderFlow.Console.Models;

public class OrderItem
{
    [XmlElement("product")]
    public Product Product { get; set; } = new Product();

    [XmlElement("quantity")]
    public int Quantity { get; set; }

    [XmlIgnore]
    [JsonIgnore]
    public decimal TotalPrice => Product.Price * Quantity;
}
