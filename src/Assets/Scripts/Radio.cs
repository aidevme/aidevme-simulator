using System.Collections.Generic;
using UnityEngine;

/// <summary>Villám's voice on the radio. The clips and their texts come from Tools/build_radio.py.</summary>
public class Radio : MonoBehaviour
{
    readonly Dictionary<string, string> texts = new Dictionary<string, string>();
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly HashSet<string> mentioned = new HashSet<string>();
    readonly List<string> chats = new List<string>();
    AudioSource source;
    float nextChat, nextAlarm;
    int chat;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        foreach (var line in Resources.Load<TextAsset>("Radio/lines").text.Split('\n'))
        {
            var parts = line.Trim().Split('\t');
            if (parts.Length < 2) continue;
            texts[parts[0]] = parts[1];
            clips[parts[0]] = Resources.Load<AudioClip>("Radio/" + parts[0]);
            if (parts[0].StartsWith("chat")) chats.Add(parts[0]);
        }
    }

    public float Volume { set => source.volume = value; }

    /// <summary>Starts a conversation; returns the spoken text for the subtitle.</summary>
    public string Greet()
    {
        mentioned.Clear();
        nextAlarm = 0;
        return Speak("hello", 4);
    }

    public string SayGoodbye() => Speak("bye", 0);

    /// <summary>Picks something to say now, or returns null. The place is a line about what is nearby, or null.</summary>
    public string Next(bool stalling, bool sinking, string place)
    {
        if ((stalling || sinking) && Time.time > nextAlarm)
        {
            nextAlarm = Time.time + 12;
            return Speak(stalling ? "slow" : "low", 8);
        }
        if (source.isPlaying || Time.time < nextChat) return null;
        if (place != null && mentioned.Add(place)) return Speak(place, 12);
        return Speak(chats[chat++ % chats.Count], Random.Range(14f, 22f));
    }

    public void SetPaused(bool paused)
    {
        if (paused) source.Pause();
        else source.UnPause();
    }

    /// <summary>Seconds that the current line takes.</summary>
    public float Length => source.clip != null ? source.clip.length : 0;

    string Speak(string line, float pause)
    {
        source.clip = clips[line];
        source.Play();
        nextChat = Time.time + source.clip.length + pause;
        return "Villám:  " + texts[line];
    }
}
