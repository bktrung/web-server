namespace SDK;

public class HttpReasonPhrase
{
    public static string GetByCode(HttpResponseCode code) => code switch
    {
        HttpResponseCode.Ok => "OK",
        HttpResponseCode.BadRequest => "Bad Request",
        HttpResponseCode.NotFound => "Not Found",
        HttpResponseCode.InternalServerError => "Internal Server Error",
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, null)
    };
}