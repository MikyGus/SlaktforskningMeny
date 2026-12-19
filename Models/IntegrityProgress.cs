namespace Slaktforskning.Models;

public sealed record IntegrityProgress(
    string FilePath,
    long BytesProcessed,
    long TotalBytes)
{
    public double Percentage => TotalBytes > 0 ? Math.Clamp(BytesProcessed * 100.0 / TotalBytes, 0, 100) : 100;
}
