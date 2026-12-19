namespace Slaktforskning.Models
{
    public sealed record IntegrityResult(
        string FilePath,
        IntegrityStatus Status,
        string? ExpectedHash = null,
        string? ActualHash = null,
        string? ErrorMessage = null)
    {
        public bool IsAcceptable => Status is IntegrityStatus.Valid or IntegrityStatus.ModifiedConfiguration;
    }
}
