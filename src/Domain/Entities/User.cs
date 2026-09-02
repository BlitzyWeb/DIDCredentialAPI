using DID.Domain.Enums;

namespace DID.Domain.Entities;

public sealed class User : Entity
{
    private User()
    {
    }

    private User(
        string phoneNumber,
        string fullName,
        DateOnly dateOfBirth,
        string bvn,
        string nin,
        string pinHash) : this()
    {
        PhoneNumber = phoneNumber;
        FullName = fullName;
        DateOfBirth = dateOfBirth;
        Bvn = bvn;
        Nin = nin;
        PinHash = pinHash;
        Status = AccountStatus.PendingVerification;
    }

    public string PhoneNumber { get; private set; } = null!;
    public string FullName { get; private set; } = null!;
    public DateOnly DateOfBirth { get; private set; }
    public string Bvn { get; private set; } = null!;
    public string Nin { get; private set; } = null!;
    public string PinHash { get; private set; } = null!;
    public AccountStatus Status { get; private set; }

    public static User Register(
        string phoneNumber,
        string fullName,
        DateOnly dateOfBirth,
        string bvn,
        string nin,
        string pinHash) => new(phoneNumber, fullName, dateOfBirth, bvn, nin, pinHash);

    public void Activate(DateTimeOffset now)
    {
        Status = AccountStatus.Active;
        Touch(now);
    }

    public void Suspend(DateTimeOffset now)
    {
        Status = AccountStatus.Suspended;
        Touch(now);
    }

    public void ChangePinHash(string pinHash, DateTimeOffset now)
    {
        PinHash = pinHash;
        Touch(now);
    }
}
