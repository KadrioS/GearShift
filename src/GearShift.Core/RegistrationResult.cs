namespace GearShift.Core;

public enum RegistrationResult
{
    Accepted,
    InvalidId,
    ReservedPrefix,
    InvalidToken,
    Duplicate,
    Locked
}
