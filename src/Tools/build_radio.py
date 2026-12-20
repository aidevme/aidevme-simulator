"""Speaks the lines in Assets/Resources/Radio/lines.txt and makes them sound like an aircraft radio.

    pip install piper-tts numpy scipy
    python Tools/build_radio.py <voice.onnx>

Voice: hu_HU-imre-medium (CC0) from https://huggingface.co/rhasspy/piper-voices,
with its .onnx.json file next to it. Run this again after changing a line.
"""
import sys
import wave
from pathlib import Path

import numpy as np
from piper_tts import PiperVoice, SynthesisConfig
from scipy.signal import butter, sosfilt

FOLDER = Path(__file__).resolve().parent.parent / "Assets/Resources/Radio"


def band(signal, low, high, rate):
    return sosfilt(butter(4, [low, high], "bandpass", fs=rate, output="sos"), signal)


def radio(voice, rate, random):
    """Narrow band, overdriven, with hiss, a click when the key goes down and a squelch tail."""
    lead, tail = int(0.16 * rate), int(0.22 * rate)
    speech = np.concatenate([np.zeros(lead), voice / np.abs(voice).max(), np.zeros(tail)])
    speech = np.tanh(band(speech, 280, 3700, rate) * 2.2) * 0.75
    hiss = band(random.normal(size=speech.size), 500, 3200, rate)
    level = np.full(speech.size, 0.018)
    level[: int(0.05 * rate)] = 0.22
    level[-int(0.15 * rate):] = 0.28
    crackle = (random.random(speech.size) < 0.0006) * random.normal(size=speech.size) * 0.25
    result = speech + hiss / hiss.std() * level + band(crackle, 400, 3500, rate)
    fade = int(0.004 * rate)
    result[:fade] *= np.linspace(0, 1, fade)
    result[-fade:] *= np.linspace(1, 0, fade)
    return result / np.abs(result).max() * 0.85


def main():
    voice = PiperVoice.load(sys.argv[1])
    rate = voice.config.sample_rate
    random = np.random.default_rng(1)
    for line in (FOLDER / "lines.txt").read_text(encoding="utf-8").splitlines():
        name, text = line.split("\t")
        chunks = voice.synthesize(text, SynthesisConfig(noise_scale=0.5, noise_w_scale=0.333, length_scale=1.08))
        speech = np.concatenate([chunk.audio_float_array for chunk in chunks])
        sound = (radio(speech, rate, random) * 32767).astype("<i2")
        with wave.open(str(FOLDER / f"{name}.wav"), "wb") as file:
            file.setnchannels(1)
            file.setsampwidth(2)
            file.setframerate(rate)
            file.writeframes(sound.tobytes())
        print(f"{name}: {sound.size / rate:.1f} s")


main()
