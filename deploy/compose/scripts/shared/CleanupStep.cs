internal static class CleanupStep
{
    public static async Task<bool> Run(string item, Func<Task> action, CancellationToken cancellationToken)
    {
        try
        {
            await action();
            return true;
        }
        // The next steps still run, and the state is kept for another try.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            Console.Error.WriteLine($"{item}: failed: {exception.Message}");
            return false;
        }
    }
}
