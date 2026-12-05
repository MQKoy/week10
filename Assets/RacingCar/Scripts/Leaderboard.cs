using System;
using System.Collections.Generic;
using UnityEngine;

public static class Leaderboard
{
    [Serializable]
    public class Entry
    {
        public float time;
        public string car;
        public string date;
    }

    [Serializable]
    class Data
    {
        public List<Entry> entries = new List<Entry>();
    }

    public const int MaxEntries = 10;
    const string Key = "RacingCar.Leaderboard";

    public static List<Entry> Load()
    {
        try
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                Data data = JsonUtility.FromJson<Data>(json);
                if (data != null && data.entries != null) return data.entries;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Leaderboard could not be read: " + e.Message);
        }
        return new List<Entry>();
    }

    public static int Add(float time, string car)
    {
        List<Entry> list = Load();

        int index = list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            if (time < list[i].time) { index = i; break; }
        }
        if (index >= MaxEntries) return -1;

        list.Insert(index, new Entry { time = time, car = car, date = DateTime.Now.ToString("yyyy-MM-dd") });
        if (list.Count > MaxEntries) list.RemoveRange(MaxEntries, list.Count - MaxEntries);

        PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Data { entries = list }));
        PlayerPrefs.Save();
        return index;
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    public static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int minutes = (int)(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return minutes.ToString("00") + ":" + rest.ToString("00.000");
    }
}
