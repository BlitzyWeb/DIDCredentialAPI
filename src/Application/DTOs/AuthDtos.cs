namespace DID.Application.DTOs;

public sealed record RegisterCustomerRequest(
    string Bvn,
    string Nin,
    string FullName,
    DateOnly DateOfBirth,
    string PhoneNumber,
    string Pin);

public sealed record LoginRequest(string PhoneNumber, string Pin);

public sealed record ChangePinRequest(string CurrentPin, string NewPin);

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, CustomerProfileResponse User);

public sealed record CustomerProfileResponse(
    Guid Id,
    string PhoneNumber,
    string FullName,
    DateOnly DateOfBirth,
    string BvnMasked,
    string NinMasked,
    string AccountStatus);

public sealed record RegistrationResponse(CustomerProfileResponse User, VerificationStatusResponse Verification);
