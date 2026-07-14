using System;

namespace DogBreederApi.Domain.Exceptions;

public abstract class CustomException : Exception
{
    protected CustomException(string message) : base(message) { }
}

public class DomainException : CustomException
{
    public DomainException(string message) : base(message) { }
}

public class NotFoundException : CustomException
{
    public NotFoundException(string message) : base(message) { }
}

public class ForbiddenException : CustomException
{
    public ForbiddenException(string message) : base(message) { }
}

public class UnauthorizedException : CustomException
{
    public UnauthorizedException(string message) : base(message) { }
}
