using SDK;

namespace Server.RequestReader;

public interface IRequestReader
{
    Task<WRequest> ReadRequestAsync(CancellationToken cancellationToken);
}