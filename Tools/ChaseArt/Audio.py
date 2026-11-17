"""Original ESCAPE chase score and sound effects, rendered with standard Python."""

import io
import math
import random
import struct
import wave
from pathlib import Path

RATE = 32_000
TAU = math.tau


def pitch(note):
    """Convert a MIDI note number to Hz."""
    return 440 * 2 ** ((note - 69) / 12)


class Score:
    def __init__(self, duration, *, loop=False):
        self.samples = [0.0] * round(duration * RATE)
        self.loop = loop

    def _mix(self, offset, value):
        if self.loop:
            offset %= len(self.samples)
        if 0 <= offset < len(self.samples):
            self.samples[offset] += value

    def tone(
        self,
        at,
        duration,
        start,
        level,
        *,
        end=None,
        timbre=(1.0,),
        attack=0.008,
        release=0.035,
        decay=0.0,
    ):
        """Place a harmonic oscillator with an optional exponential pitch sweep."""
        count = round(duration * RATE)
        offset = round(at * RATE)
        glide = math.log(end / start) / duration if end is not None else 0.0
        for i in range(count):
            time = i / RATE
            turns = start * (math.expm1(glide * time) / glide if glide else time)
            phase = TAU * turns
            envelope = min(1.0, time / attack, (count - i - 1) / (RATE * release))
            envelope *= math.exp(-decay * time)
            value = sum(
                amplitude * math.sin(harmonic * phase)
                for harmonic, amplitude in enumerate(timbre, 1)
                if amplitude
            )
            self._mix(offset + i, level * envelope * value)

    def noise(self, at, duration, level, *, low=240.0, high=3_800.0, seed=0):
        """Place a short band of filtered noise with rounded attack and decay."""
        count = round(duration * RATE)
        offset = round(at * RATE)
        rng = random.Random(seed)
        slow = 0.0
        fast = 0.0
        high_coefficient = 1.0 - math.exp(-TAU * high / RATE)
        low_coefficient = 1.0 - math.exp(-TAU * low / RATE)
        for i in range(count):
            unit = i / max(1, count - 1)
            white = rng.uniform(-1.0, 1.0)
            fast += high_coefficient * (white - fast)
            slow += low_coefficient * (white - slow)
            envelope = min(1.0, unit / 0.035) * (1.0 - unit) ** 2
            self._mix(offset + i, (fast - slow) * level * envelope)

    def wav(self):
        peak = max(abs(sample) for sample in self.samples)
        gain = min(1.0, 0.86 / peak) if peak else 1.0
        values = (round(32_767 * gain * sample) for sample in self.samples)
        output = io.BytesIO()
        with wave.open(output, "wb") as stream:
            stream.setparams((1, 2, RATE, len(self.samples), "NONE", "not compressed"))
            stream.writeframes(struct.pack(f"<{len(self.samples)}h", *values))
        return output.getvalue()


BELL = (1.0, 0.32, 0.09, 0.10)
PLUCK = (1.0, 0.43, 0.14, 0.08)
REED = (1.0, 0.0, 0.23, 0.0, 0.10, 0.0, 0.04)


def effects():
    jump = Score(0.24)
    jump.tone(0, 0.20, 185, 0.37, end=515, timbre=REED, decay=5)
    jump.noise(0, 0.11, 0.32, high=1_700, seed=17)

    land = Score(0.23)
    land.tone(0, 0.15, 102, 0.43, end=42, decay=12)
    land.noise(0, 0.17, 0.54, high=1_200, seed=53)
    land.noise(0.037, 0.12, 0.31, low=850, high=3_200, seed=187)

    slide = Score(0.36)
    slide.noise(0, 0.35, 0.67, low=320, high=3_800, seed=216)
    slide.noise(0.040, 0.26, 0.32, low=900, high=5_100, seed=47)
    slide.tone(0.018, 0.19, 135, 0.22, end=74, timbre=PLUCK, decay=7)

    coin = Score(0.29)
    coin.tone(0, 0.14, pitch(81), 0.38, timbre=BELL, decay=9, attack=0.003)
    coin.tone(0.059, 0.20, pitch(88), 0.42, timbre=BELL, decay=10, attack=0.003)

    speed = Score(0.48)
    speed.noise(0.01, 0.39, 0.47, low=460, high=4_100, seed=171)
    for index, semitone in enumerate((64, 69, 76)):
        speed.tone(index * 0.082, 0.24, pitch(semitone), 0.31,
                   end=pitch(semitone + 2), timbre=PLUCK, decay=6)

    spring = Score(0.50)
    for index, level in enumerate((0.45, 0.29, 0.17)):
        spring.tone(index * 0.105, 0.18, 230 + index * 42, level,
                    end=485 + index * 70, timbre=REED, decay=8)
    spring.tone(0.27, 0.18, pitch(86), 0.23, timbre=BELL, decay=11)

    checkpoint = Score(0.80)
    for index, semitone in enumerate((62, 69, 74, 76)):
        checkpoint.tone(index * 0.106, 0.43, pitch(semitone), 0.31,
                        timbre=BELL, decay=7)
    checkpoint.tone(0.115, 0.53, pitch(50), 0.17, decay=3)

    capture = Score(0.85)
    capture.noise(0, 0.41, 0.77, low=145, high=4_100, seed=417)
    capture.tone(0, 0.48, 224, 0.41, end=48, timbre=REED, decay=4)
    capture.tone(0.036, 0.65, 158, 0.28, end=40, timbre=PLUCK, decay=3)
    capture.tone(0.40, 0.21, 59, 0.18, decay=6)

    warning = Score(0.67)
    for offset, level in ((0.0, 0.39), (0.26, 0.34)):
        warning.tone(offset, 0.28, 78, level, end=51, decay=6)
        warning.tone(offset + 0.012, 0.18, 247, level * 0.43, end=215, timbre=REED, decay=9)

    return {
        "Jump": jump,
        "Land": land,
        "Slide": slide,
        "CoinPickup": coin,
        "SpeedShoePickup": speed,
        "SpringShoePickup": spring,
        "Checkpoint": checkpoint,
        "Capture": capture,
        "PursuitWarning": warning,
    }


def music():
    beat = 60 / 132
    chase = Score(32 * beat, loop=True)
    bass_roots = (45, 45, 43, 45, 41, 41, 40, 44)
    ostinato = (
        (0.00, 0), (0.50, 0), (1.00, 12), (1.50, 0), (2.00, 0),
        (2.50, 7), (3.00, 12), (3.75, 0),
    )

    for bar, root in enumerate(bass_roots):
        bar_start = 4 * bar * beat
        for strike, interval in ostinato:
            chase.tone(bar_start + strike * beat, 0.21, pitch(root - 12 + interval),
                       0.24, timbre=PLUCK, decay=7)
        for strike in (0.0, 1.5, 2.5):
            chase.tone(bar_start + strike * beat, 0.22, 122, 0.38, end=45, decay=8)
        for strike in (1.0, 3.0):
            at = bar_start + strike * beat
            chase.noise(at, 0.12, 0.42, low=570, high=5_400, seed=bar * 5 + int(strike))
            chase.tone(at, 0.09, 203, 0.14, end=101, decay=13)
        for step in range(8):
            at = bar_start + step * beat / 2
            chase.noise(at, 0.07 if step != 7 else 0.12, 0.16 if step % 2 else 0.09,
                        low=1_800, high=9_500, seed=bar * 8 + step)
        for interval, level in ((0, 0.064), (7, 0.043), (12, 0.026)):
            chase.tone(bar_start - 0.20, 4 * beat + 0.42, pitch(root + interval),
                       level, timbre=REED, attack=0.33, release=0.36)

    phrases = (
        (0.5, 69), (1.25, 70), (2, 76), (3.5, 74), (5.5, 72), (6.25, 69),
        (8.5, 67), (9.25, 70), (10, 74), (11.5, 72), (13, 71), (14.5, 69),
        (16.5, 69), (17.25, 72), (18, 77), (19.5, 76), (21, 72), (22.5, 69),
        (24.5, 68), (25.25, 71), (26, 76), (27.5, 74), (29, 71), (30.5, 68),
    )
    for strike, note in phrases:
        chase.tone(strike * beat, 0.34, pitch(note), 0.17, timbre=REED, decay=4.5)
        chase.tone((strike + 0.75) * beat, 0.22, pitch(note), 0.039,
                   timbre=REED, decay=7)

    return chase


def build(out):
    for name, score in effects().items():
        out.audio(name, score.wav())
    out.audio("PursuitMusic", music().wav(), loop=True)


def render_audio(destination):
    destination = Path(destination)
    destination.mkdir(parents=True, exist_ok=True)
    for name, score in effects().items():
        (destination / f"{name}.wav").write_bytes(score.wav())
    (destination / "PursuitMusic.wav").write_bytes(music().wav())


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", type=Path)
    render_audio(parser.parse_args().destination)
