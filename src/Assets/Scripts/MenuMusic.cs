using UnityEngine;

/// <summary>The music of the menus: it plays while you choose and while the world loads, and fades when you fly.
/// The loop comes from Tools/build_music.py.</summary>
public class MenuMusic : MonoBehaviour
{
    const float Loudness = 0.55f, FadeIn = 0.6f, FadeOut = 1.6f; // seconds for the fades

    /// <summary>Whether the music should be heard now.</summary>
    public bool Playing;

    AudioSource source;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Music/Menu");
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = 0;
        source.ignoreListenerPause = true;
    }

    void Update()
    {
        if (source.clip == null) return;
        // Unscaled time: the game stands still in the menus.
        float step = Time.unscaledDeltaTime * Loudness / (Playing ? FadeIn : FadeOut);
        source.volume = Mathf.MoveTowards(source.volume, Playing ? Loudness : 0, step);
        if (Playing && !source.isPlaying) source.Play();
        // It starts from the top the next time, rather than somewhere in the middle.
        else if (!Playing && source.volume <= 0 && source.isPlaying) source.Stop();
    }
}
