using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class ClientService(IClientRepository clients) : IClientService
{
    public async Task<IReadOnlyList<ClientResponse>> ListAsync(int userId, CancellationToken ct = default) =>
        (await clients.ListAsync(userId, ct)).Select(ToResponse).ToList();

    public async Task<Result<ClientResponse>> CreateAsync(int userId, ClientRequest request, CancellationToken ct = default)
    {
        var cleaned = Clean(request);
        if (await clients.NameExistsAsync(userId, cleaned.Name, null, ct))
        {
            return DuplicateName;
        }

        var clientId = await clients.CreateAsync(userId, cleaned, ct);
        return ToResponse((await clients.GetAsync(userId, clientId, ct))!);
    }

    public async Task<Result<ClientResponse>> UpdateAsync(int userId, int clientId, ClientRequest request, CancellationToken ct = default)
    {
        var cleaned = Clean(request);
        if (await clients.GetAsync(userId, clientId, ct) is null)
        {
            return Error.NotFound("Client");
        }

        if (await clients.NameExistsAsync(userId, cleaned.Name, clientId, ct))
        {
            return DuplicateName;
        }

        await clients.UpdateAsync(userId, clientId, cleaned, ct);
        return ToResponse((await clients.GetAsync(userId, clientId, ct))!);
    }

    public async Task<Result> DeleteAsync(int userId, int clientId, CancellationToken ct = default) =>
        await clients.DeleteAsync(userId, clientId, ct) ? Result.Success() : Error.NotFound("Client");

    private static readonly Error DuplicateName = Error.Conflict("name", "You already have a client with this name.");

    private static ClientRequest Clean(ClientRequest request) =>
        new(request.Name.Trim(), Text.Clean(request.Email));

    private static ClientResponse ToResponse(Client client) => new(client.ClientId, client.Name, client.Email);
}
