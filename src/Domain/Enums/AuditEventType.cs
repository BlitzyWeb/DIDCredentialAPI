namespace DID.Domain.Enums;

public enum AuditEventType
{
    RegistrationStarted = 1,
    RegistrationCompleted = 2,
    LoginSucceeded = 3,
    LoginFailed = 4,
    PinChanged = 5,
    CbnVerificationStarted = 6,
    CbnVerificationCompleted = 7,
    CredentialIssuanceStarted = 8,
    CredentialIssuanceCompleted = 9,
    CredentialRevoked = 10,
    DocumentUploaded = 11,
    DocumentDeleted = 12,
    AdministrativeAction = 13
}
