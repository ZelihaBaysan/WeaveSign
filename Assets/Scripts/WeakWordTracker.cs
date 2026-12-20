using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WeakWordTracker : MonoBehaviour
{
    [System.Serializable]
    public class WordStat
    {
        public string word;
        public int attempts;
        public int successes;
        public int totalScore;
    }

    private Dictionary<string, WordStat> stats =
        new Dictionary<string, WordStat>();


    public void RecordResult(
        string word,
        int score,
        bool success
    )
    {
        if (!stats.ContainsKey(word))
        {
            stats[word] = new WordStat
            {
                word = word,
                attempts = 0,
                successes = 0,
                totalScore = 0
            };
        }

        WordStat stat = stats[word];

        stat.attempts++;

        if (success)
        {
            stat.successes++;
        }

        stat.totalScore += score;

        Debug.Log(
            "WeakWordTracker -> "
            + word
            + " | Deneme: "
            + stat.attempts
            + " | Baþarý: "
            + stat.successes
            + " | Ortalama Skor: "
            + GetAverageScore(word)
        );
    }


    public float GetAverageScore(
        string word
    )
    {
        if (
            !stats.ContainsKey(word)
            || stats[word].attempts == 0
        )
        {
            return 0f;
        }

        WordStat stat = stats[word];

        return (float)stat.totalScore
            / stat.attempts;
    }


    public float GetSuccessRate(
        string word
    )
    {
        if (
            !stats.ContainsKey(word)
            || stats[word].attempts == 0
        )
        {
            return 0f;
        }

        WordStat stat = stats[word];

        return (float)stat.successes
            / stat.attempts;
    }


    public List<string> GetWeakestWords(
        int count = 3
    )
    {
        return stats.Values
            .Where(stat => stat.attempts > 0)

            // Önce baþarý oraný düþük olanlar
            .OrderBy(stat =>
                (float)stat.successes
                / stat.attempts
            )

            // Eþitse ortalama skoru düþük olan
            .ThenBy(stat =>
                (float)stat.totalScore
                / stat.attempts
            )

            .Take(count)

            .Select(stat => stat.word)

            .ToList();
    }


    public void PrintWeakestWords()
    {
        List<string> weakWords =
            GetWeakestWords(3);

        Debug.Log(
            "En zayýf kelimeler: "
            + string.Join(", ", weakWords)
        );
    }
}