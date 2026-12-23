namespace Slaktforskning.Models;

public sealed record CollectionCopyProgress(
    string CurrentFile,
    int CompletedFiles,
    int TotalFiles,
    long BytesCopied,
    long TotalBytes,
    long CurrentFileBytesCopied,
    long CurrentFileSize,
    TimeSpan Elapsed,
    CollectionCopyStage Stage = CollectionCopyStage.Copying,
    double? VerificationPercentage = null)
{
    public double OverallPercentage =>
        TotalBytes > 0
            ? Math.Clamp(
                BytesCopied * 100.0 / TotalBytes,
                0,
                100)
            : 0;

    public double CurrentFilePercentage =>
        CurrentFileSize > 0
            ? Math.Clamp(
                CurrentFileBytesCopied * 100.0 /
                    CurrentFileSize,
                0,
                100)
            : 100;

    public double BytesPerSecond =>
        Elapsed.TotalSeconds > 0
            ? BytesCopied / Elapsed.TotalSeconds
            : 0;

    public double MiBPerSecond =>
        BytesPerSecond / 1048576d;

    public TimeSpan? EstimatedRemaining
    {
        get
        {
            if (BytesCopied >= TotalBytes)
                return TimeSpan.Zero;

            if (BytesPerSecond <= 0 ||
                Elapsed.TotalSeconds < 2)
            {
                return null;
            }

            return TimeSpan.FromSeconds(
                (TotalBytes - BytesCopied) /
                BytesPerSecond);
        }
    }
}