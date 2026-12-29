"""Generate original short arcade audio for the integration scene."""
import math
import random
import struct
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Project/Audio"
RATE = 22050
RNG = random.Random(41)


def write_wave(path, samples):
    path.parent.mkdir(parents=True, exist_ok=True)
    peak = max(1.0, max(abs(x) for x in samples))
    with wave.open(str(path), "wb") as output:
        output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x / peak)) * 26000)) for x in samples))


def tone(frequency, duration, end=None, noise=0):
    count = int(RATE * duration)
    phase = 0
    out = []
    for i in range(count):
        t = i / count
        hz = frequency + ((end or frequency) - frequency) * t
        phase += 2 * math.pi * hz / RATE
        envelope = min(1, t * 35) * (1 - t) ** 1.8
        out.append(envelope * (math.sin(phase) + 0.22 * math.sin(phase * 2) + noise * RNG.uniform(-1, 1)))
    return out


def cue(name, notes):
    out = []
    for frequency, duration, end, noise in notes:
        out.extend(tone(frequency, duration, end, noise))
    write_wave(ROOT / "SFX" / (name + ".wav"), out)


cue("SFX_EyeAttack", [(650, .12, 1100, .08), (900, .13, 450, .05)])
cue("SFX_PoopBomb", [(210, .16, 90, .3), (130, .23, 55, .55)])
cue("SFX_PigeonCoo", [(340, .14, 290, .03), (300, .21, 245, .03)])
cue("SFX_HumanRecruited", [(440, .09, 440, 0), (554, .09, 554, 0), (659, .22, 659, 0)])
cue("SFX_PlayerHit", [(190, .22, 75, .35)])
cue("SFX_Food", [(590, .08, 700, 0), (790, .12, 850, 0)])
cue("SFX_Tribute", [(510, .10, 610, .02)])
cue("SFX_HumanDefeated", [(260, .17, 100, .15)])

# Bright 16-bar arcade loop: swung offbeats, walking bass, short chords and drums.
beat = 0.42
bars = 16
length = int(RATE * beat * 4 * bars)
mix = [0.0] * length
chords = [(48, 4, 7), (55, 4, 7), (57, 3, 7), (53, 4, 7),
          (50, 3, 7), (55, 4, 7), (48, 4, 7), (55, 4, 7)]
melody_steps = [0, 2, 4, 7, 9, 12]
def add(start_beat, samples, volume):
    start = int(start_beat * beat * RATE)
    for j, sample in enumerate(samples):
        mix[(start + j) % length] += sample * volume
def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)

for bar in range(bars):
    root, third, fifth = chords[bar % len(chords)]
    base = bar * 4
    for beat_offset, note in zip((0, 1.5, 2, 3.5), (root, root + fifth, root + 12, root + fifth)):
        add(base + beat_offset, tone(hz(note), .20), .30)
    for offset in (.5, 1.5, 2.5, 3.5):
        for interval in (third + 12, fifth + 12):
            add(base + offset, tone(hz(root + interval), .13), .09)
    for offset in (0, 2):
        add(base + offset, tone(115, .15, 42, .04), .42)
    for offset in (1, 3):
        add(base + offset, tone(180, .11, 95, 1.1), .25)
    for tick in range(8):
        add(base + tick * .5, tone(4200, .045, 2900, 1.4), .075 if tick % 2 else .045)
    for k, offset in enumerate((0, .75, 1.5, 2.25, 3, 3.5)):
        degree = melody_steps[(bar * 5 + k * 2 + (bar // 4)) % len(melody_steps)]
        frequency = hz(root + 24 + degree)
        add(base + offset, tone(frequency, .19), .16)
        add(base + offset, tone(frequency * 2, .075), .035)
write_wave(ROOT / "BGM" / "BGM_CityLoop.wav", mix)

# Gentle title theme with plucked notes, soft sustained chords and a light pulse.
beat = 0.625
bars = 8
length = int(RATE * beat * 4 * bars)
mix = [0.0] * length
title_chords = [(60, 4, 7), (55, 4, 7), (57, 3, 7), (53, 4, 7),
                (60, 4, 7), (52, 3, 7), (53, 4, 7), (55, 4, 7)]

def soft_note(frequency, duration, sustained=False):
    samples = []
    for i in range(int(RATE * duration)):
        t = i / RATE
        phase = 2 * math.pi * frequency * t
        envelope = (min(1, t / .15) * min(1, (duration - t) / .22)
                    if sustained else min(1, t / .012) * math.exp(-4 * t / duration))
        samples.append(envelope * (math.sin(phase) + .22 * math.sin(2 * phase)
                                   + .06 * math.sin(3 * phase)))
    return samples

for bar, (root, third, fifth) in enumerate(title_chords):
    base = bar * 4
    for interval in (0, third, fifth):
        add(base, soft_note(hz(root + interval), 2.35, True), .045)
    for offset, interval in zip((0, .75, 1.5, 2.25, 3, 3.5), (0, 7, third + 12, 7, 12, fifth + 12)):
        add(base + offset, soft_note(hz(root + interval), .52), .17)
    add(base, soft_note(hz(root - 12), .75), .16)
    add(base + 2, soft_note(hz(root - 12), .75), .12)
    for offset, interval in zip((.5, 1.75, 2.5, 3.75), (12, third + 12, fifth + 12, third + 12)):
        add(base + offset, soft_note(hz(root + interval), .38), .09)
write_wave(ROOT / "BGM" / "BGM_TitleBreeze.wav", mix)
