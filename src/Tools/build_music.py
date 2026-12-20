"""Composes the music of the menus: an original boom-bap hip hop loop, made from nothing but arithmetic.

    pip install numpy
    python Tools/build_music.py

Writes Assets/Resources/Music/Menu.wav: eight bars at 88 beats per minute that repeat without a seam,
because every sound that rings past the end continues at the beginning.
"""
import wave
from pathlib import Path

import numpy as np

OUTPUT = Path(__file__).resolve().parent.parent / "Assets/Resources/Music/Menu.wav"
RATE = 44100
TEMPO = 88
BARS = 8
BEAT = 60 / TEMPO
SWING = 0.58  # where the off-beat sixteenth falls within its eighth: 0.5 is straight
LENGTH = int(round(BARS * 4 * BEAT * RATE))
random = np.random.default_rng(7)


def when(bar, step):
    """Seconds at a sixteenth step (0..15) of a bar, with the off-beats played late."""
    eighth, off = divmod(step, 2)
    return (bar * 4 + eighth / 2 + (SWING / 2 if off else 0)) * BEAT


def add(track, sound, at, gain=1.0, pan=0.0):
    """Mixes a sound into the stereo track; what passes the end wraps to the start."""
    index = (int(at * RATE) + np.arange(len(sound))) % LENGTH
    np.add.at(track[:, 0], index, sound * gain * min(1, 1 - pan))
    np.add.at(track[:, 1], index, sound * gain * min(1, 1 + pan))


def time(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def filtered(sound, low=None, high=None):
    """Keeps the band between two frequencies, with gentle slopes."""
    spectrum = np.fft.rfft(sound)
    f = np.fft.rfftfreq(len(sound), 1 / RATE)
    if low: spectrum *= 1 / np.sqrt(1 + (low / np.maximum(f, 1e-6)) ** 4)
    if high: spectrum *= 1 / np.sqrt(1 + (f / high) ** 4)
    return np.fft.irfft(spectrum, len(sound))


def note(semitones_from_a4):
    return 440 * 2 ** (semitones_from_a4 / 12)


def kick():
    t = time(0.42)
    pitch = 46 + 95 * np.exp(-t * 28)
    body = np.sin(2 * np.pi * np.cumsum(pitch) / RATE) * np.exp(-t * 9)
    click = filtered(random.standard_normal(len(t)), 1500, 6000) * np.exp(-t * 300) * 0.35
    return np.tanh((body + click) * 1.8)


def snare():
    t = time(0.3)
    noise = filtered(random.standard_normal(len(t)), 900, 7500) * np.exp(-t * 19)
    tone = (np.sin(2 * np.pi * 190 * t) + 0.5 * np.sin(2 * np.pi * 285 * t)) * np.exp(-t * 26)
    return np.tanh(noise * 0.9 + tone * 0.8)


def hat(open_=False):
    t = time(0.32 if open_ else 0.07)
    return filtered(random.standard_normal(len(t)), 7000) * np.exp(-t * (11 if open_ else 70))


def bass(frequency, seconds):
    t = time(seconds + 0.12)
    glide = frequency * (1 + 0.5 * np.exp(-t * 40))
    wave_ = np.sin(2 * np.pi * np.cumsum(glide) / RATE)
    envelope = np.minimum(1, t * 200) * np.minimum(1, (seconds + 0.12 - t) / 0.12) * np.exp(-t * 1.1)
    return np.tanh(wave_ * envelope * 1.6)


def keys(frequency, seconds):
    """An electric piano: a soft tone with a bell on top that dies quickly, and a slow tremolo."""
    t = time(seconds)
    tone = np.sin(2 * np.pi * frequency * t + 1.1 * np.exp(-t * 5) * np.sin(2 * np.pi * frequency * 2 * t))
    bell = 0.25 * np.sin(2 * np.pi * frequency * 4 * t) * np.exp(-t * 14)
    envelope = np.minimum(1, t * 120) * np.exp(-t * 1.5) * np.minimum(1, (seconds - t) / 0.08)
    return (tone + bell) * envelope * (1 + 0.18 * np.sin(2 * np.pi * 4.4 * t))


def pluck(frequency):
    t = time(0.9)
    saw = sum(np.sin(2 * np.pi * frequency * k * t) / k for k in range(1, 7))
    return filtered(saw * np.exp(-t * 6) * np.minimum(1, t * 300), high=2600)


# Two bars for each chord: A minor 9, F major 7, D minor 9, E 7 sharp 9. Semitones from A4.
CHORDS = [
    (-24, [-12, -9, -5, -2, 2]),    # A2 | A3 C4 E4 G4 B4
    (-28, [-16, -12, -9, -5, -2]),  # F2 | F3 A3 C4 E4 G4
    (-31, [-19, -16, -12, -9, -5]), # D2 | D3 F3 A3 C4 E4
    (-29, [-17, -13, -7, -2, 1]),   # E2 | E3 G#3 D4 G4 A#4... the sharp nine rubs against the third
]
# A minor pentatonic for the melody, as (bar, step, semitones); the answer comes two bars later.
MELODY = [
    (0, 6, 3), (0, 9, 7), (0, 12, 10), (1, 2, 7), (1, 6, 3), (1, 11, 0),
    (2, 6, 7), (2, 9, 10), (2, 12, 12), (3, 3, 10), (3, 8, 7),
    (4, 6, 3), (4, 9, 5), (4, 12, 7), (5, 2, 5), (5, 6, 3), (5, 11, 0),
    (6, 4, 2), (6, 8, 7), (6, 11, 10), (7, 2, 11), (7, 6, 7), (7, 12, 2),
]

drums = np.zeros((LENGTH, 2))
low = np.zeros((LENGTH, 2))
music = np.zeros((LENGTH, 2))
KICK, SNARE, HAT, OPEN = kick(), snare(), hat(), hat(True)

for bar in range(BARS):
    last = bar % 4 == 3
    for step in ([0, 7, 10] if bar % 2 == 0 else [0, 3, 10, 11] if not last else [0, 3, 10, 13, 15]):
        add(drums, KICK, when(bar, step), 0.95 if step in (0, 10) else 0.7)
    for step in (4, 12):
        add(drums, SNARE, when(bar, step) + 0.004, 0.75)
    if last: add(drums, SNARE, when(bar, 15), 0.3)  # a ghost note into the turnaround
    for step in range(16):
        if step % 2 == 0 or step in (3, 11) or (last and step > 11):
            loud = 0.22 if step % 4 == 0 else 0.15 if step % 2 == 0 else 0.08
            add(drums, HAT, when(bar, step), loud * random.uniform(0.8, 1.1), 0.25)
    if bar % 2 == 1: add(drums, OPEN, when(bar, 14), 0.13, 0.25)

    root, chord = CHORDS[bar // 2]
    first = bar % 2 == 0
    # The bass follows the kick: a long note, then short ones that push to the next bar.
    for step, steps in ([(0, 6), (7, 2), (10, 5)] if first else [(0, 3), (3, 6), (10, 3), (13, 3)]):
        octave = 12 if (not first and step == 13) else 0
        add(low, bass(note(root - 12 + octave), steps * BEAT / 4 * 0.95), when(bar, step), 0.8)
    # The chord is struck on the one and answered softly on the off-beat.
    for step, seconds, loud in ([(0, BEAT * 2.4, 0.11), (7, BEAT * 1.2, 0.07)] if first else [(2, BEAT * 1.6, 0.08), (10, BEAT * 1.3, 0.09)]):
        for i, key in enumerate(chord):
            add(music, keys(note(key), seconds), when(bar, step) + i * 0.012, loud, (i - 2) * 0.18)

for bar, step, key in MELODY:
    sound = pluck(note(key))
    add(music, sound, when(bar, step), 0.085, 0.3)
    add(music, sound, when(bar, step) + BEAT * 0.75, 0.03, -0.5)  # an echo on the other side

# The record it was sampled from: a little crackle and warmth.
crackle = (random.random(LENGTH) > 0.9996) * random.uniform(-1, 1, LENGTH)
dust = filtered(crackle, 800, 6000) * 1.2 + filtered(random.standard_normal(LENGTH), 200, 3000) * 0.004
music = np.stack([filtered(music[:, c], 120, 5200) + dust for c in range(2)], axis=1)

mix = np.tanh((drums * 0.9 + low * 0.75 + music * 1.5) * 1.1)
mix *= 0.89 / np.abs(mix).max()
with wave.open(str(OUTPUT), "wb") as file:
    file.setnchannels(2)
    file.setsampwidth(2)
    file.setframerate(RATE)
    file.writeframes((mix * 32767).astype("<i2").tobytes())
print(f"{OUTPUT}: {LENGTH / RATE:.2f} s, {OUTPUT.stat().st_size / 1e6:.1f} MB, "
      f"rms {np.sqrt((mix ** 2).mean()):.3f}, drums {np.abs(drums).max():.2f}, bass {np.abs(low).max():.2f}, music {np.abs(music).max():.2f}")
