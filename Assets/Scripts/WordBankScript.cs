using System.Collections.Generic;
using UnityEngine;

public class WordBank: MonoBehaviour
{
    public static WordBank instance;

    public const int MAX_SAME_STARTING_LETTERS = 1;
    public const int WORD_LIST_COUNT = 15;
    public const string WORD_LIST_RESOURCE_NAME = "words";

    public List<List<string>> wordLists = new(WORD_LIST_COUNT + 1);
    private readonly Dictionary<char, int> activeStartingLetterCounts = new();
    private readonly HashSet<string> activeWords = new(System.StringComparer.OrdinalIgnoreCase);

    void Awake()
    {
        instance = this;

        for (int i = 0; i < WORD_LIST_COUNT + 1; i++)
        {
            wordLists.Add(new List<string>());
        }

        TextAsset wordListAsset = Resources.Load<TextAsset>(WORD_LIST_RESOURCE_NAME);
        if (wordListAsset == null)
        {
            Debug.LogError($"WordBank could not find a word list asset named \"{WORD_LIST_RESOURCE_NAME}\" in Resources.", this);
            return;
        }

        string[] words = wordListAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (string rawWord in words)
        {
            string word = rawWord.Trim();
            if (word.Length < 1 || word.Length > WORD_LIST_COUNT)
            {
                continue;
            }

            wordLists[word.Length].Add(word);
        }
    }

    public string GetRandomEnglishWord(int minLetters, int maxLetters)
    {
        if (minLetters < 1 || maxLetters > WORD_LIST_COUNT || minLetters > maxLetters)
        {
            Debug.LogError($"Requested word length range {minLetters}-{maxLetters} is out of bounds. Must be between 1 and {WORD_LIST_COUNT}, and min must be less than or equal to max. Returning empty string.", this);
            return "";
        }

        List<string> pool = new();
        for (int i = minLetters; i <= maxLetters; i++)
        {
            pool.AddRange(wordLists[i]);
        }

        if (pool.Count == 0)
        {
            Debug.LogError($"No words available in length range {minLetters}-{maxLetters}.", this);
            return "";
        }

        List<string> validCandidates = new();
        foreach (string candidate in pool)
        {
            char firstLetter = char.ToLowerInvariant(candidate[0]);
            if (GetActiveCount(firstLetter) < MAX_SAME_STARTING_LETTERS && !IsWordActive(candidate))
            {
                validCandidates.Add(candidate);
            }
        }

        string selectedWord;
        if (validCandidates.Count > 0)
        {
            selectedWord = validCandidates[Random.Range(0, validCandidates.Count)];
        }
        else
        {
            List<string> nonActiveCandidates = new();
            foreach (string candidate in pool)
            {
                if (!IsWordActive(candidate))
                {
                    nonActiveCandidates.Add(candidate);
                }
            }

            if (nonActiveCandidates.Count > 0)
            {
                selectedWord = nonActiveCandidates[Random.Range(0, nonActiveCandidates.Count)];
                Debug.LogWarning($"No available words under max same starting letter cap ({MAX_SAME_STARTING_LETTERS}) for length range {minLetters}-{maxLetters}. Falling back to any non-active word.", this);
            }
            else
            {
                Debug.LogWarning($"No available non-active words for length range {minLetters}-{maxLetters}. All words are currently active.", this);
                return "";
            }
        }

        RegisterWord(selectedWord);
        return selectedWord;
    }

    public void ReleaseWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return;
        }

        activeWords.Remove(word);

        char firstLetter = char.ToLowerInvariant(word[0]);
        if (!activeStartingLetterCounts.TryGetValue(firstLetter, out int currentCount))
        {
            return;
        }

        if (currentCount <= 1)
        {
            activeStartingLetterCounts.Remove(firstLetter);
        }
        else
        {
            activeStartingLetterCounts[firstLetter] = currentCount - 1;
        }
    }

    private int GetActiveCount(char firstLetter)
    {
        if (activeStartingLetterCounts.TryGetValue(firstLetter, out int count))
        {
            return count;
        }

        return 0;
    }

    private void RegisterWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return;
        }

        activeWords.Add(word);

        char firstLetter = char.ToLowerInvariant(word[0]);
        activeStartingLetterCounts[firstLetter] = GetActiveCount(firstLetter) + 1;
    }

    private bool IsWordActive(string word)
    {
        return activeWords.Contains(word);
    }

    void Start()
    {
        
    }

    void Update()
    {
        
    }
}
