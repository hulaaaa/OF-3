using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace OrderFlow.Console.Models;

[XmlRoot("order")]
public class Order
{
    [XmlAttribute("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [XmlElement("customerId")]
    [JsonPropertyName("customerId")]
    public int CustomerId { get; set; }

    [XmlElement("orderDate")]
    [JsonPropertyName("orderDate")]
    public DateTime OrderDate { get; set; }

    [XmlElement("status")]
    [JsonPropertyName("status")]
    public OrderStatus Status { get; set; }

    [XmlArray("items")]
    [XmlArrayItem("item")]
    [JsonPropertyName("items")]
    public List<OrderItem> Items { get; set; } = new List<OrderItem>();



    [XmlIgnore]
    [JsonIgnore]
    public decimal TotalAmount => Items.Sum(i => i.TotalPrice);
}
