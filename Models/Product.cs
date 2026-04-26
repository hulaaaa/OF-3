using System.Xml.Serialization;

namespace OrderFlow.Console.Models;

public class Product
{
    [XmlAttribute("id")]
    public int Id { get; set; }

    [XmlElement("name")]
    public string Name { get; set; } = "";

    [XmlElement("category")]
    public string Category { get; set; } = "";

    [XmlElement("price")]
    public decimal Price { get; set; }
}
