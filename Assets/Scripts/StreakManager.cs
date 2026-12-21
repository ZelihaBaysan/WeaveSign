using System;
using UnityEngine;
using TMPro;

public class StreakManager : MonoBehaviour
{
    private const string StreakKey = "CurrentStreak";
    private const string LastPracticeDateKey = "LastPracticeDate";

    public TMP_Text streakText;

    public int CurrentStreak
    {
        get
        {
            return PlayerPrefs.GetInt(
                StreakKey,
                0
            );
        }
    }

    void Start()
    {
        UpdateStreakText();
    }

    public void RegisterPractice()
    {
        string today =
            DateTime.Now.ToString(
                "yyyy-MM-dd"
            );

        string lastPracticeDate =
            PlayerPrefs.GetString(
                LastPracticeDateKey,
                ""
            );

        if (lastPracticeDate == today)
        {
            UpdateStreakText();

            Debug.Log(
                "Bugünün pratiði zaten streak'e eklendi."
            );

            return;
        }

        int newStreak = 1;

        if (!string.IsNullOrEmpty(lastPracticeDate))
        {
            DateTime lastDate;

            if (
                DateTime.TryParse(
                    lastPracticeDate,
                    out lastDate
                )
            )
            {
                DateTime yesterday =
                    DateTime.Now.Date.AddDays(-1);

                if (
                    lastDate.Date == yesterday
                )
                {
                    newStreak =
                        CurrentStreak + 1;
                }
            }
        }

        PlayerPrefs.SetInt(
            StreakKey,
            newStreak
        );

        PlayerPrefs.SetString(
            LastPracticeDateKey,
            today
        );

        PlayerPrefs.Save();

        UpdateStreakText();

        Debug.Log(
            "STREAK -> "
            + newStreak
            + " gün"
        );
    }

    void UpdateStreakText()
    {
        if (streakText != null)
        {
            streakText.text =
                "Seri: "
                + CurrentStreak
                + " gün";
        }
    }

    public void ResetStreak()
    {
        PlayerPrefs.DeleteKey(
            StreakKey
        );

        PlayerPrefs.DeleteKey(
            LastPracticeDateKey
        );

        PlayerPrefs.Save();

        UpdateStreakText();

        Debug.Log(
            "Streak sýfýrlandý."
        );
    }
}