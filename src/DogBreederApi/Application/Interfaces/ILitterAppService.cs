using DogBreederApi.Application.DTOs;
using DogBreederApi.Domain.Enums;

namespace DogBreederApi.Application.Interfaces;

public interface ILitterAppService
{
    Task<LitterDto> PublishAsync(Guid litterId, CancellationToken ct = default);

    Task<PagedResponse<LitterDto>> GetLittersAsync(
        LitterStatus? statusFilter,
        int pageNumber, int pageSize, CancellationToken ct = default);
}
