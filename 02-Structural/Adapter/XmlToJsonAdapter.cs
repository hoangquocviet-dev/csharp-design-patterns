namespace DesignPatterns.Structural.Adapter;

public interface IJsonDataProvider {
    string GetJson();
}

public class LegacyXmlService {
    public string GetXml() => "<data><id>101</id></data>";
}

public class XmlToJsonAdapter : IJsonDataProvider {
    private readonly LegacyXmlService _xmlService = new();
    public string GetJson()
    {
        var xml = _xmlService.GetXml();
        var start = xml.IndexOf("<id>", System.StringComparison.Ordinal);
        var end = xml.IndexOf("</id>", System.StringComparison.Ordinal);
        var id = (start >= 0 && end > start) ? xml.Substring(start + 4, end - start - 4) : "0";
        return $"{{\"id\": {id}}}";
    }
}
