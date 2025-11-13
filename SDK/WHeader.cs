using Microsoft.Extensions.Primitives;

namespace SDK;

public class WHeader
{
    public required string Name { get; set; }
    public required StringValues Values { get; set; }
}