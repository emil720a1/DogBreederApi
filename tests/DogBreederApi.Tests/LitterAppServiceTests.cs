using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using FluentAssertions;
using DogBreederApi.Application.Services;
using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;
using DogBreederApi.Domain.Exceptions;
using DogBreederApi.Domain.Interfaces;

namespace DogBreederApi.Tests;

public class LitterAppServiceTests
{
    private readonly Mock<ILitterRepository> _mockLitterRepo;
    private readonly Mock<IBreederBenefitRepository> _mockBenefitRepo;
    private readonly Mock<IAuditLogRepository> _mockAuditLogRepo;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<INotificationService> _mockNotificationService;
    private readonly Mock<ILogger<LitterAppService>> _mockLogger;
    private readonly TimeProvider _timeProvider;
    
    private readonly LitterAppService _service;

    public LitterAppServiceTests()
    {
        _mockLitterRepo = new Mock<ILitterRepository>();
        _mockBenefitRepo = new Mock<IBreederBenefitRepository>();
        _mockAuditLogRepo = new Mock<IAuditLogRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockNotificationService = new Mock<INotificationService>();
        _mockLogger = new Mock<ILogger<LitterAppService>>();
        _timeProvider = TimeProvider.System;

        _service = new LitterAppService(
            _mockLitterRepo.Object,
            _mockBenefitRepo.Object,
            _mockAuditLogRepo.Object,
            _mockUnitOfWork.Object,
            _mockNotificationService.Object,
            _timeProvider,
            _mockLogger.Object
        );
    }

    [Fact]
    public async Task PublishAsync_WhenValidRequest_ShouldPublishAndConsumeLimit()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var litterId = Guid.NewGuid();

        var litter = CreateLitter(litterId, breederId, LitterStatus.Approved);
        var benefit = CreateBreederBenefit(breederId, freeLimit: 5, usedCount: 2);

        _mockLitterRepo.Setup(x => x.GetByIdAsync(litterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
            
        _mockBenefitRepo.Setup(x => x.GetByBreederIdAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(benefit);

        // Act
        var result = await _service.PublishAsync(litterId, breederId);

        // Assert
        litter.Status.Should().Be(LitterStatus.Published);
        benefit.UsedCount.Should().Be(3); // 2 + 1 consumed limit

        _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(breederId, litterId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenLimitExceeded_ShouldLogAuditAndThrowDomainException()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var litterId = Guid.NewGuid();

        var litter = CreateLitter(litterId, breederId, LitterStatus.Approved);
        var benefit = CreateBreederBenefit(breederId, freeLimit: 3, usedCount: 3); // Free limit reached

        _mockLitterRepo.Setup(x => x.GetByIdAsync(litterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
            
        _mockBenefitRepo.Setup(x => x.GetByBreederIdAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(benefit);

        // Act
        Func<Task> act = async () => await _service.PublishAsync(litterId, breederId);

        // Assert
        await act.Should().ThrowAsync<DomainException>();

        // Verify Audit Log was written and saved for the failed attempt
        _mockAuditLogRepo.Verify(x => x.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        
        // Verify we did not commit a transaction for publishing
        _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PublishAsync_WhenBreederDoesNotOwnLitter_ShouldThrowForbiddenException()
    {
        // Arrange
        var ownerBreederId = Guid.NewGuid();
        var requestingBreederId = Guid.NewGuid(); // A different breeder ID
        var litterId = Guid.NewGuid();

        var litter = CreateLitter(litterId, ownerBreederId, LitterStatus.Approved);

        _mockLitterRepo.Setup(x => x.GetByIdAsync(litterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);

        // Act
        Func<Task> act = async () => await _service.PublishAsync(litterId, requestingBreederId);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();

        // Ensure no persistence or notifications occurred
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Test Helpers ---
    // DDD entities with private setters usually require reflection or specialized test constructors.
    // Reflection is used here to safely Arrange the objects in required states.

    private Litter CreateLitter(Guid id, Guid breederId, LitterStatus status)
    {
        var litter = (Litter)Activator.CreateInstance(typeof(Litter), nonPublic: true)!;
        SetPrivateProperty(litter, "Id", id);
        SetPrivateProperty(litter, "BreederId", breederId);
        SetPrivateProperty(litter, "Status", status);
        return litter;
    }

    private BreederBenefit CreateBreederBenefit(Guid breederId, int freeLimit, int usedCount)
    {
        var benefit = (BreederBenefit)Activator.CreateInstance(typeof(BreederBenefit), nonPublic: true)!;
        SetPrivateProperty(benefit, "BreederId", breederId);
        SetPrivateProperty(benefit, "FreeLimit", freeLimit);
        SetPrivateProperty(benefit, "UsedCount", usedCount);
        return benefit;
    }

    private void SetPrivateProperty<T>(T instance, string propertyName, object value)
    {
        var prop = typeof(T).GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        prop?.SetValue(instance, value);
    }
}
