using DogBreederApi.Application.DTOs;
using DogBreederApi.Application.Interfaces;
using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;
using DogBreederApi.Domain.Exceptions;
using DogBreederApi.Domain.Interfaces;

namespace DogBreederApi.Application.Services;

public class LitterAppService : ILitterAppService
{
    private readonly ILitterRepository _litterRepo;
    private readonly IBreederBenefitRepository _benefitRepo;
    private readonly IAuditLogRepository _auditLogRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LitterAppService> _logger;

    public LitterAppService(
        ILitterRepository litterRepo,
        IBreederBenefitRepository benefitRepo,
        IAuditLogRepository auditLogRepo,
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        TimeProvider timeProvider,
        ILogger<LitterAppService> logger)
    {
        _litterRepo = litterRepo;
        _benefitRepo = benefitRepo;
        _auditLogRepo = auditLogRepo;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<LitterDto> PublishAsync(Guid litterId, Guid breederId, CancellationToken ct = default)
    {
        var litter = await _litterRepo.GetByIdAsync(litterId, ct);
        if (litter is null)
            throw new NotFoundException($"Litter with id '{litterId}' was not found.");

        litter.EnsureOwnedBy(breederId);

        var benefit = await _benefitRepo.GetByBreederIdAsync(breederId, ct);
        if (benefit is null)
            throw new NotFoundException($"Breeder benefit record for breeder '{breederId}' was not found.");

        // Limit exceeded — log attempt (best-effort) and throw DomainException
        if (!benefit.HasFreePublishesAvailable)
        {
            await _auditLogRepo.AddAsync(
                AuditLog.Create(litterId, "Publish attempt failed - limits exceeded", _timeProvider), ct);

            try
            {
                await _unitOfWork.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to write audit log for exceeded limit on litter {LitterId}", litterId);
            }

            throw new DomainException($"Free publish limit exceeded. Limit: {benefit.FreeLimit}, Used: {benefit.UsedCount}.");
        }

        // Start transaction for successful publish
        await _unitOfWork.BeginTransactionAsync(ct);

        benefit.ConsumeFreePublish();
        litter.Publish();

        await _auditLogRepo.AddAsync(
            AuditLog.Create(litterId, "Published for free", _timeProvider), ct);

        await _unitOfWork.SaveChangesAsync(ct);
        await _unitOfWork.CommitTransactionAsync(ct);

        _logger.LogInformation(
            "Litter {LitterId} published for breeder {BreederId}. Used {Used}/{Limit}",
            litterId, breederId, benefit.UsedCount, benefit.FreeLimit);

        // Do not call notifications inside the transaction
        await _notificationService.SendPublishedEmailAsync(breederId, litterId, ct);

        return LitterDto.FromEntity(litter);
    }

    public async Task<PagedResponse<LitterDto>> GetLittersAsync(
        Guid breederId, LitterStatus? statusFilter,
        int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var totalCount = await _litterRepo.CountByBreederIdAsync(breederId, statusFilter, ct);
        var dtos = await _litterRepo.GetLittersProjectedAsync(breederId, statusFilter, pageNumber, pageSize, ct);
        return new PagedResponse<LitterDto>(dtos, pageNumber, pageSize, totalCount);
    }
}
