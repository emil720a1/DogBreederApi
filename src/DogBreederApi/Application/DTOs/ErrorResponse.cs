namespace DogBreederApi.Application.DTOs;

public record ErrorResponse(int StatusCode, string Error, string Message);
