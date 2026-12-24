namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// Questions asked one after the other whose answers may come in another
/// order: an answer to a question older than the one already answered is
/// dropped. An answer is not made to wait for a newer question, or a player
/// that changes all the time would never show anything. Not thread-safe by itself.
/// </summary>
internal sealed class NewestAnswer
{
    private int _asked;
    private int _answered;

    /// <summary>The number of a new question.</summary>
    public int Ask() => ++_asked;

    /// <summary>Whether the answer to this question is still news.</summary>
    public bool Accept(int question)
    {
        if (question <= _answered)
            return false;

        _answered = question;
        return true;
    }
}
