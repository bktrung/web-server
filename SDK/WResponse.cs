namespace SDK;

public class WResponse
{
    public string HttpVersion { get; set; } = "HTTP/1.1";
    public HttpResponseCode StatusCode { get; set; } = HttpResponseCode.NotFound;
    public string ReasonPhrase { get; set; } = string.Empty;
    public int ContentLength { get; set; } 
    public string ContentType { get; set; } = "text/html";
    public IResponseBodyWriter ResponseBodyWriter { get; set; } = NullResponseBodyWriter.Instance;
}