internal static class FileLock
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);

    public static async Task<FileStream> Acquire(string path, string busyMessage, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return await Poll.For(Timeout, RetryDelay, _ => Task.FromResult(TryOpen(path)), cancellationToken)
            ?? throw new ScriptFailure(busyMessage);
    }

    private static FileStream? TryOpen(string path)
    {
        try
        {
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        // Another command holds the file; the caller tries again until its deadline.
        catch (IOException) when (File.Exists(path))
        {
            return null;
        }
    }
}
