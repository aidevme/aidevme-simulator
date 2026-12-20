using UnityEngine;

/// <summary>What drives the aircraft, for its sound.</summary>
public enum EngineKind { Piston, Jet, HeavyJet, Rocket }

/// <summary>Synthesises engine and wind noise. Sits on the same object as the AudioListener.</summary>
public class EngineSound : MonoBehaviour
{
    // Written by the game, read by the audio thread.
    [System.NonSerialized] public volatile float Power, Wind, Volume;
    /// <summary>An EngineKind.</summary>
    [System.NonSerialized] public volatile int Kind;

    double phase, phase2, phase3;
    float power, spool, wind, volume, lowPass, roar, roar2, rumble;
    uint noise = 2463534242;
    float sampleRate;

    void Awake() => sampleRate = AudioSettings.outputSampleRate;

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (sampleRate <= 0) return;
        var kind = (EngineKind)Kind;
        // A turbine is higher and smaller in a business jet, lower and wider in an airliner; the spacecraft hums.
        float whine = kind == EngineKind.Jet ? 2900 : kind == EngineKind.HeavyJet ? 1750 : 420;
        float depth = kind == EngineKind.Jet ? 0.7f : kind == EngineKind.HeavyJet ? 1.5f : 1.0f;
        float tones = kind == EngineKind.Rocket ? 2.5f : 1;
        for (int i = 0; i < data.Length; i += channels)
        {
            power += (Power - power) * 0.0002f;
            spool += (Power - spool) * 0.00003f; // a turbine takes its time to follow the lever
            wind += (Wind - wind) * 0.0002f;
            volume += (Volume - volume) * 0.0005f;

            noise ^= noise << 13;
            noise ^= noise >> 17;
            noise ^= noise << 5;
            float white = noise / 2147483648f - 1;
            lowPass += (white - lowPass) * (0.02f + 0.1f * wind);

            float engine;
            if (kind == EngineKind.Piston)
            {
                phase = (phase + (38 + 55 * power) / sampleRate) % 1.0;
                float a = (float)(phase * 2 * System.Math.PI);
                engine = (Mathf.Sin(a) + 0.6f * Mathf.Sin(2 * a + 0.4f) + 0.4f * Mathf.Sin(3 * a) + 0.25f * Mathf.Sin(5 * a + 1)) * (0.035f + 0.05f * power);
            }
            else
            {
                // The whine of the compressors, slightly out of tune with each other, over the roar of the exhaust and a deep rumble.
                float f = whine * (0.42f + 0.62f * spool);
                phase = (phase + f / sampleRate) % 1.0;
                phase2 = (phase2 + f * 1.013 / sampleRate) % 1.0;
                phase3 = (phase3 + f * 0.502 / sampleRate) % 1.0;
                float tone = Mathf.Sin((float)(phase * 2 * System.Math.PI)) + 0.8f * Mathf.Sin((float)(phase2 * 2 * System.Math.PI))
                    + 0.6f * Mathf.Sin((float)(phase3 * 2 * System.Math.PI));
                roar += (white - roar) * (0.05f + 0.12f * spool) / depth;
                roar2 += (roar - roar2) * 0.5f;
                rumble += (white - rumble) * 0.004f;
                engine = 0.6f * (tone * (0.004f + 0.007f * spool) * tones
                    + roar2 * (0.10f + 0.50f * spool * spool)
                    + rumble * (1.0f + 3.0f * spool) * depth);
            }

            float sample = (engine + lowPass * 0.5f * wind) * volume;
            for (int c = 0; c < channels; c++) data[i + c] += sample;
        }
    }
}
