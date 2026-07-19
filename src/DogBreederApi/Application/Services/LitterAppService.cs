using DogBreederApi.Application.DTOs;
using DogBreederApi.Application.Interfaces;
using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;
using DogBreederApi.Domain.Exceptions;
using DogBreederApi.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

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
    private readonly ICurrentBreederContext _breederContext;

    public LitterAppService(
        ILitterRepository litterRepo,
        IBreederBenefitRepository benefitRepo,
        IAuditLogRepository auditLogRepo,
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        TimeProvider timeProvider,
        ILogger<LitterAppService> logger,
        ICurrentBreederContext breederContext)
    {
        _litterRepo = litterRepo;
        _benefitRepo = benefitRepo;
        _auditLogRepo = auditLogRepo;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
        _logger = logger;
        _breederContext = breederContext;
    }

    public async Task<LitterDto> PublishAsync(Guid litterId, CancellationToken ct = default)
    {
        var breederId = _breederContext.BreederId;

        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var limitConsumed = await _benefitRepo.TryConsumeFreePublishAtomicAsync(breederId, ct);
            if (!limitConsumed)
            {
                await _auditLogRepo.AddAsync(
                    AuditLog.Create(litterId, "Publish attempt failed - limits exceeded", _timeProvider), ct);
                
                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);
                
                throw new DomainException("Free publish limit exceeded.");
            }

            var litterPublished = await _litterRepo.TryPublishAtomicAsync(litterId, breederId, ct);
            if (!litterPublished)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                throw new DomainException($"Failed to publish litter {litterId}. It may not exist, is not owned by you, or is already published.");
            }

            await _auditLogRepo.AddAsync(
                AuditLog.Create(litterId, "Published for free", _timeProvider), ct);

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
        }
        catch (DomainException)
        {
            throw;
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }

        _logger.LogInformation("Litter {LitterId} published for breeder {BreederId}.", litterId, breederId);

        await _notificationService.SendPublishedEmailAsync(breederId, litterId, ct);

        var litter = await _litterRepo.GetByIdAsync(litterId, ct);
        return LitterDto.FromEntity(litter!);
    }

    public async Task<PagedResponse<LitterDto>> GetLittersAsync(
        LitterStatus? statusFilter,
        int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var breederId = _breederContext.BreederId;
        var totalCount = await _litterRepo.CountByBreederIdAsync(breederId, statusFilter, ct);
        var dtos = await _litterRepo.GetLittersProjectedAsync(breederId, statusFilter, pageNumber, pageSize, ct);
        return new PagedResponse<LitterDto>(dtos, pageNumber, pageSize, totalCount);
    }
}
