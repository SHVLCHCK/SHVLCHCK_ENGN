// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Something slow that is done beside the program, such as reading a picture, so that the program never stops for it.</summary>
/// <typeparam name="T">What comes out of it.</typeparam>
/// <param name="work">The work. It must not use the graphics card.</param>
internal sealed class BackgroundWork<T>(Func<T> work)
    where T : class
{
    private readonly Task<T> task = Task.Run(work);

    public bool IsFinished => task.IsCompleted;

    /// <summary>Waits until it is finished.</summary>
    public void Wait()
    {
        ((IAsyncResult)task).AsyncWaitHandle.WaitOne();
    }

    /// <summary>Gives the result of finished work.</summary>
    /// <param name="problem">What is wrong with a file, or null.</param>
    /// <returns>The result, or null when there is a problem.</returns>
    public T? Take(out string? problem)
    {
        try
        {
            problem = null;
            return task.GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            problem = exception.Message;
            return null;
        }
    }
}
