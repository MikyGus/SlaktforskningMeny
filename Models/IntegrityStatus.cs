namespace Slaktforskning.Models;

public enum IntegrityStatus
{
    Valid,
    ModifiedConfiguration,
    HashMismatch,
    Missing,
    ReadError,
    InvalidExpectedHash
}
