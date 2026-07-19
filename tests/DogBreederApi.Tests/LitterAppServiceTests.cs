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
using DogBreederApi.Application.Interfaces;

namespace DogBreederApi.Tests;

public class LitterAppServiceTests
{
    private readonly Mock<ILitterRepository> _mockLitterRepo;
    private readonly Mock<IBreederBenefitRepository> _mockBenefitRepo;
    private readonly Mock<IAuditLogRepository> _mockAuditLogRepo;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<INotificationService> _mockNotificationService;
    private readonly Mock<ILogger<LitterAppService>> _mockLogger;
    private readonly Mock<ICurrentBreederContext> _mockBreederContext;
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
        _mockBreederContext = new Mock<ICurrentBreederContext>();
        _timeProvider = TimeProvider.System;

        _service = new LitterAppService(
            _mockLitterRepo.Object,
            _mockBenefitRepo.Object,
            _mockAuditLogRepo.Object,
            _mockUnitOfWork.Object,
            _mockNotificationService.Object,
            _timeProvider,
            _mockLogger.Object,
            _mockBreederContext.Object
        );
    }

    [Fact]
    public async Task PublishAsync_WhenValidRequest_ShouldPublishAndConsumeLimit()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var litterId = Guid.NewGuid();
        var litter = CreateLitter(litterId, breederId, LitterStatus.Published);

        _mockBreederContext.Setup(c => c.BreederId).Returns(breederId);

        _mockBenefitRepo.Setup(x => x.TryConsumeFreePublishAtomicAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
            
        _mockLitterRepo.Setup(x => x.TryPublishAtomicAsync(litterId, breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockLitterRepo.Setup(x => x.GetByIdAsync(litterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);

        // Act
        var result = await _service.PublishAsync(litterId);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(litterId);

        _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(breederId, litterId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenLimitExceeded_ShouldLogAuditAndThrowDomainException()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var litterId = Guid.NewGuid();

        _mockBreederContext.Setup(c => c.BreederId).Returns(breederId);

        // Simulate atomic update returning false (limit exceeded)
        _mockBenefitRepo.Setup(x => x.TryConsumeFreePublishAtomicAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        Func<Task> act = async () => await _service.PublishAsync(litterId);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("Free publish limit exceeded.");

        // Verify Audit Log was written and saved for the failed attempt
        _mockAuditLogRepo.Verify(x => x.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once); // Saves audit log
        _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once); // Commits audit log
        
        // Verify we did not attempt to publish
        _mockLitterRepo.Verify(x => x.TryPublishAtomicAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PublishAsync_WhenLitterNotFoundOrNotOwned_ShouldRollbackAndThrowDomainException()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var litterId = Guid.NewGuid();

        _mockBreederContext.Setup(c => c.BreederId).Returns(breederId);

        _mockBenefitRepo.Setup(x => x.TryConsumeFreePublishAtomicAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Simulate atomic update returning false (litter not found, wrong status, or wrong owner)
        _mockLitterRepo.Setup(x => x.TryPublishAtomicAsync(litterId, breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        Func<Task> act = async () => await _service.PublishAsync(litterId);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage($"Failed to publish litter {litterId}*");

        // Verify transaction was rolled back to revert the TryConsumeFreePublishAtomicAsync
        _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        
        // Ensure no notifications occurred
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PublishAsync_WhenGeneralExceptionOccurs_ShouldRollbackAndRethrow()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var litterId = Guid.NewGuid();

        _mockBreederContext.Setup(c => c.BreederId).Returns(breederId);

        _mockBenefitRepo.Setup(x => x.TryConsumeFreePublishAtomicAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockLitterRepo.Setup(x => x.TryPublishAtomicAsync(litterId, breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Simulate a general failure during SaveChangesAsync (e.g. AuditLog insert fails)
        _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database connection lost"));

        // Act
        Func<Task> act = async () => await _service.PublishAsync(litterId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Database connection lost");

        // Verify transaction was rolled back
        _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

        // Verify no notification was sent
        _mockNotificationService.Verify(x => x.SendPublishedEmailAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Test Helpers ---
    private Litter CreateLitter(Guid id, Guid breederId, LitterStatus status)
    {
        var litter = (Litter)Activator.CreateInstance(typeof(Litter), nonPublic: true)!;
        SetPrivateProperty(litter, "Id", id);
        SetPrivateProperty(litter, "BreederId", breederId);
        SetPrivateProperty(litter, "Status", status);
        return litter;
    }

    private void SetPrivateProperty<T>(T instance, string propertyName, object value)
    {
        var prop = typeof(T).GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        prop?.SetValue(instance, value);
    }
}

