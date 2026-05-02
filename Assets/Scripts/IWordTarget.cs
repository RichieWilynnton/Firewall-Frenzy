public interface IWordTarget
{
    string GetWord();
    int GetWordLength();
    void TypeWordUpToIndex(int index);
    void OnWordCompleted();
}