namespace SDK;

public interface IRequestReader
{
    Task<WRequest> ReadRequestAsync(CancellationToken cancellationToken);
}