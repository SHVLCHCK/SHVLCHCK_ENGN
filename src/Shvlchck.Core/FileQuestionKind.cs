// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>Which of the system's windows for files a <see cref="FileQuestion"/> opens.</summary>
public enum FileQuestionKind
{
    /// <summary>The player chooses a file that exists.</summary>
    OpenFile,

    /// <summary>The player chooses where to save a file. The system asks before it takes the name of one that exists.</summary>
    SaveFile,

    /// <summary>The player chooses a folder that exists.</summary>
    ChooseFolder,
}
