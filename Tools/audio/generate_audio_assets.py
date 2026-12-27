#!/usr/bin/env python3
"""本地合成《破阵协议》音效、环境底噪与战斗音乐，全部输出为可重复生成的 WAV。"""

from __future__ import annotations

import json
import math
from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Resources" / "Audio" / "Generated"
METRICS = ROOT / "TestResults" / "Audio" / "audio_metrics.json"
RATE = 44100


def noise(count: int, rng: np.random.Generator) -> np.ndarray:
    return rng.standard_normal(count)


def filtered_noise(count: int, low: float, high: float, rng: np.random.Generator,
                   order: int = 2) -> np.ndarray:
    raw = noise(count, rng)
    low = max(15.0, min(low, RATE * 0.45))
    high = max(low + 20.0, min(high, RATE * 0.48))
    sos = signal.butter(order, [low, high], btype="bandpass", fs=RATE, output="sos")
    return signal.sosfilt(sos, raw)


def low_noise(count: int, cutoff: float, rng: np.random.Generator, order: int = 2) -> np.ndarray:
    sos = signal.butter(order, min(cutoff, RATE * 0.47), btype="lowpass", fs=RATE, output="sos")
    return signal.sosfilt(sos, noise(count, rng))


def high_noise(count: int, cutoff: float, rng: np.random.Generator, order: int = 2) -> np.ndarray:
    sos = signal.butter(order, min(cutoff, RATE * 0.47), btype="highpass", fs=RATE, output="sos")
    return signal.sosfilt(sos, noise(count, rng))


def sweep(count: int, start: float, end: float) -> np.ndarray:
    t = np.arange(count, dtype=np.float64) / RATE
    duration = max(0.001, count / RATE)
    frequency = start + (end - start) * (t / duration) ** 0.72
    phase = 2.0 * np.pi * np.cumsum(frequency) / RATE
    return np.sin(phase)


def decay(count: int, rate: float, attack: float = 0.001) -> np.ndarray:
    t = np.arange(count, dtype=np.float64) / RATE
    env = np.exp(-rate * t)
    if attack > 0:
        env *= np.minimum(1.0, t / attack)
    release = min(count, int(0.012 * RATE))
    if release > 1:
        env[-release:] *= np.linspace(1.0, 0.0, release)
    return env


def add_at(buffer: np.ndarray, start: float, source: np.ndarray, gain: float = 1.0,
           pan: float = 0.0) -> None:
    start_index = int(round(start * RATE))
    if start_index >= buffer.shape[0]:
        return
    count = min(source.shape[0], buffer.shape[0] - start_index)
    if count <= 0:
        return
    if buffer.ndim == 1:
        buffer[start_index:start_index + count] += source[:count] * gain
    else:
        left = math.cos((pan + 1.0) * math.pi / 4.0)
        right = math.sin((pan + 1.0) * math.pi / 4.0)
        buffer[start_index:start_index + count, 0] += source[:count] * gain * left
        buffer[start_index:start_index + count, 1] += source[:count] * gain * right


def add_wrapped(buffer: np.ndarray, start: float, source: np.ndarray, gain: float = 1.0,
                pan: float = 0.0) -> None:
    length = buffer.shape[0]
    start_index = int(round(start * RATE)) % length
    if buffer.ndim == 1:
        indices = (start_index + np.arange(source.shape[0])) % length
        np.add.at(buffer, indices, source * gain)
    else:
        left = math.cos((pan + 1.0) * math.pi / 4.0)
        right = math.sin((pan + 1.0) * math.pi / 4.0)
        indices = (start_index + np.arange(source.shape[0])) % length
        np.add.at(buffer[:, 0], indices, source * gain * left)
        np.add.at(buffer[:, 1], indices, source * gain * right)


def reflections(source: np.ndarray, echo: float = 0.18) -> np.ndarray:
    if source.ndim == 2:
        output = source.copy()
        for delay, gain in ((0.031, 0.24), (0.067, 0.16), (0.129, 0.10), (0.211, 0.06)):
            offset = int(delay * RATE)
            if offset >= output.shape[0]:
                continue
            output[offset:, 0] += source[:-offset, 0] * gain * echo
            output[offset:, 1] += source[:-offset, 1] * gain * echo * 0.86
        return output
    output = source.copy()
    for delay, gain in ((0.031, 0.24), (0.067, 0.16), (0.129, 0.10), (0.211, 0.06)):
        offset = int(delay * RATE)
        if offset < output.shape[0]:
            output[offset:] += source[:-offset] * gain * echo
    return output


def finish(buffer: np.ndarray, peak: float = 0.86, drive: float = 1.8,
           fade_seconds: float = 0.015) -> np.ndarray:
    data = np.asarray(buffer, dtype=np.float64).copy()
    data -= np.mean(data, axis=0)
    maximum = np.max(np.abs(data))
    if maximum < 1e-9:
        return data
    data /= maximum
    if drive > 1.0:
        data = np.tanh(data * drive) / np.tanh(drive)
    data *= peak / max(1e-9, np.max(np.abs(data)))
    fade = min(data.shape[0], int(fade_seconds * RATE))
    if fade > 1:
        if data.ndim == 1:
            data[-fade:] *= np.linspace(1.0, 0.0, fade)
        else:
            data[-fade:] *= np.linspace(1.0, 0.0, fade)[:, None]
    return data


def weapon_shot(kind: str, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    config = {
        "rifle": (0.48, 92.0, 68.0, 46.0, 0.060, 0.30, 0.86, 0.63),
        "pistol": (0.36, 118.0, 82.0, 56.0, 0.047, 0.23, 0.78, 0.73),
        "shotgun": (0.72, 64.0, 43.0, 30.0, 0.110, 0.48, 1.10, 0.53),
        "rail": (1.04, 52.0, 26.0, 18.0, 0.075, 0.42, 1.20, 0.70),
        "enemy": (0.46, 78.0, 58.0, 38.0, 0.075, 0.30, 0.75, 0.57),
    }
    duration, sub_start, sub_end, sub_floor, burst, decay_rate, drive, tone = config[kind]
    count = int(duration * RATE)
    output = np.zeros(count, dtype=np.float64)
    transient_count = min(count, int((0.035 if kind != "shotgun" else 0.065) * RATE))
    transient = high_noise(transient_count, 2100, rng) * decay(transient_count, 150 + seed % 17, 0.00025)
    output[:transient_count] += transient * (0.42 + tone * 0.25)
    body = filtered_noise(count, 240 + seed % 50, 2600 + seed % 300, rng) * decay(count, decay_rate * 5.2, 0.0012)
    output += body * (0.52 + burst * 0.35)
    low = low_noise(count, 180 + seed % 21, rng) * decay(count, decay_rate * 3.2, 0.002)
    output += low * 0.72
    sub = sweep(count, sub_start, sub_end) * decay(count, 13.0 if kind != "shotgun" else 7.5, 0.0015)
    output += sub * (sub_floor / 48.0) * 0.36
    click_count = min(count, int(0.045 * RATE))
    click = (sweep(click_count, 1500 + seed % 180, 540) +
             high_noise(click_count, 3200, rng) * 0.35) * decay(click_count, 95.0, 0.0002)
    output[:click_count] += click * tone * 0.24
    if kind == "rail":
        charge = sweep(count, 2850, 780) * decay(count, 5.2, 0.002)
        output += charge * 0.30
        ring = (np.sin(2 * np.pi * 2360 * np.arange(count) / RATE) +
                0.55 * np.sin(2 * np.pi * 3540 * np.arange(count) / RATE)) * decay(count, 4.4, 0.001)
        output += ring * 0.15
        tail = high_noise(count, 1800, rng) * decay(count, 3.4, 0.02)
        output += tail * 0.12
    elif kind == "shotgun":
        for offset, gain in ((0.045, 0.22), (0.092, 0.13)):
            part = low_noise(min(count, int(0.16 * RATE)), 320, rng)
            part *= decay(part.shape[0], 24.0, 0.002)
            add_at(output, offset, part, gain)
    if kind != "rail":
        mech_count = min(count, int(0.07 * RATE))
        mech = filtered_noise(mech_count, 900, 4200, rng) * decay(mech_count, 120.0, 0.0003)
        add_at(output, 0.052 if kind != "shotgun" else 0.09, mech, 0.18)
    return finish(reflections(output, 0.16 if kind != "rail" else 0.26), 0.86, drive)


def hit_sound(headshot: bool) -> np.ndarray:
    rng = np.random.default_rng(410 if headshot else 409)
    duration = 0.28 if headshot else 0.16
    count = int(duration * RATE)
    output = np.zeros(count)
    transient = high_noise(min(count, int(0.035 * RATE)), 2600, rng)
    transient *= decay(transient.shape[0], 115.0 if headshot else 150.0, 0.0002)
    output[:transient.shape[0]] += transient * (0.42 if headshot else 0.30)
    body = filtered_noise(count, 380, 1900, rng) * decay(count, 26.0 if headshot else 42.0, 0.0007)
    output += body * 0.60
    low = sweep(count, 260 if headshot else 180, 110) * decay(count, 30.0, 0.0006)
    output += low * 0.40
    if headshot:
        tone = (np.sin(2 * np.pi * 2380 * np.arange(count) / RATE) +
                0.45 * np.sin(2 * np.pi * 3560 * np.arange(count) / RATE)) * decay(count, 19.0, 0.0005)
        output += tone * 0.30
    return finish(output, 0.84, 2.0)


def mechanical_click(rng: np.random.Generator, duration: float, low: float, high: float) -> np.ndarray:
    count = int(duration * RATE)
    click = filtered_noise(count, low, high, rng, order=3) * decay(count, 95.0, 0.0002)
    click += sweep(count, high * 0.55, low * 0.72) * decay(count, 65.0, 0.0003) * 0.45
    return click


def reload_sound() -> np.ndarray:
    rng = np.random.default_rng(520)
    count = int(1.05 * RATE)
    output = np.zeros(count)
    add_at(output, 0.00, mechanical_click(rng, 0.10, 320, 3100), 0.55)
    add_at(output, 0.17, low_noise(int(0.18 * RATE), 900, rng) * decay(int(0.18 * RATE), 24, 0.006), 0.30)
    add_at(output, 0.33, mechanical_click(rng, 0.13, 260, 2500), 0.72)
    add_at(output, 0.46, mechanical_click(rng, 0.10, 500, 3800), 0.50)
    add_at(output, 0.68, mechanical_click(rng, 0.14, 220, 2400), 0.76)
    add_at(output, 0.82, sweep(int(0.11 * RATE), 520, 190) * decay(int(0.11 * RATE), 32, 0.0005), 0.35)
    cloth = filtered_noise(count, 180, 1600, rng) * np.sin(np.linspace(0, math.pi, count)) ** 2
    output += cloth * 0.035
    return finish(output, 0.84, 1.6)


def warning_sound() -> np.ndarray:
    count = int(0.96 * RATE)
    output = np.zeros(count)
    for start in (0.0, 0.25, 0.50):
        pip_count = int(0.16 * RATE)
        t = np.arange(pip_count) / RATE
        pip = (np.sin(2 * np.pi * 880 * t) + 0.42 * np.sin(2 * np.pi * 1320 * t) +
               0.2 * np.sin(2 * np.pi * 440 * t))
        pip *= np.minimum(1.0, t / 0.005) * np.minimum(1.0, (0.16 - t) / 0.035)
        add_at(output, start, pip, 0.30 if start < 0.25 else 0.24)
    low = sweep(count, 96, 72) * decay(count, 4.5, 0.015)
    output += low * 0.18
    return finish(reflections(output, 0.20), 0.86, 1.5)


def ability_sound() -> np.ndarray:
    rng = np.random.default_rng(700)
    count = int(0.92 * RATE)
    output = filtered_noise(count, 220, 5200, rng) * np.sin(np.linspace(0, math.pi, count)) ** 1.6 * 0.18
    output += sweep(count, 140, 620) * decay(count, 3.8, 0.04) * 0.34
    output += sweep(count, 310, 1240) * decay(count, 5.1, 0.08) * 0.18
    output += sweep(count, 68, 44) * decay(count, 5.2, 0.01) * 0.36
    return finish(reflections(output, 0.24), 0.84, 1.8)


def pickup_sound() -> np.ndarray:
    count = int(0.54 * RATE)
    output = np.zeros(count)
    for start, freq, gain in ((0.00, 587.33, 0.32), (0.085, 783.99, 0.30), (0.17, 1174.66, 0.24)):
        part_count = int(0.28 * RATE)
        t = np.arange(part_count) / RATE
        tone = (np.sin(2 * np.pi * freq * t) + 0.25 * np.sin(2 * np.pi * freq * 2 * t)) * decay(
            part_count, 11.0, 0.002)
        add_at(output, start, tone, gain)
    high = high_noise(int(0.18 * RATE), 4000, np.random.default_rng(710)) * decay(int(0.18 * RATE), 30, 0.006)
    add_at(output, 0.13, high, 0.12)
    return finish(output, 0.80, 1.2)


def hurt_sound() -> np.ndarray:
    rng = np.random.default_rng(810)
    count = int(0.38 * RATE)
    output = low_noise(count, 680, rng) * decay(count, 20.0, 0.0015) * 0.56
    output += sweep(count, 150, 58) * decay(count, 22.0, 0.001) * 0.52
    transient = high_noise(min(count, int(0.03 * RATE)), 1700, rng) * decay(int(0.03 * RATE), 125, 0.0002)
    output[:transient.shape[0]] += transient * 0.24
    return finish(reflections(output, 0.09), 0.84, 1.8)


def victory_sound() -> np.ndarray:
    rng = np.random.default_rng(901)
    count = int(2.6 * RATE)
    output = np.zeros((count, 2), dtype=np.float64)
    notes = (196.0, 246.94, 293.66, 392.0, 493.88)
    for index, freq in enumerate(notes):
        part_count = int((2.0 - index * 0.12) * RATE)
        t = np.arange(part_count) / RATE
        envelope = np.minimum(1.0, t / 0.06) * np.exp(-0.85 * t)
        tone = (np.sin(2 * np.pi * freq * t) + 0.32 * np.sin(2 * np.pi * freq * 2 * t) +
                0.16 * np.sin(2 * np.pi * freq * 3 * t)) * envelope
        add_at(output, 0.08 + index * 0.16, tone, 0.20, (index - 2.0) * 0.16)
    shimmer = high_noise(count, 4200, rng) * np.linspace(0.0, 1.0, count) ** 2 * 0.022
    output[:, 0] += shimmer
    output[:, 1] += np.roll(shimmer, 137) * 0.9
    return finish(reflections(output, 0.34), 0.84, 1.5)


def defeat_sound() -> np.ndarray:
    rng = np.random.default_rng(902)
    count = int(2.3 * RATE)
    output = np.zeros((count, 2), dtype=np.float64)
    notes = (196.0, 146.83, 110.0, 73.42)
    for index, freq in enumerate(notes):
        part_count = int((1.9 - index * 0.12) * RATE)
        t = np.arange(part_count) / RATE
        envelope = np.minimum(1.0, t / 0.05) * np.exp(-0.95 * t)
        tone = (np.sin(2 * np.pi * freq * t) + 0.38 * np.sin(2 * np.pi * freq * 0.5 * t) +
                0.15 * np.sin(2 * np.pi * freq * 2 * t)) * envelope
        add_at(output, index * 0.30, tone, 0.23, (1 - index) * 0.10)
    wind = low_noise(count, 420, rng) * np.sin(np.linspace(0, math.pi, count)) ** 2
    output[:, 0] += wind * 0.045
    output[:, 1] += np.roll(wind, 211) * 0.04
    return finish(reflections(output, 0.25), 0.82, 1.4)


def seamless_noise(count: int, low: float, high: float, rng: np.random.Generator,
                   channels: int = 2) -> np.ndarray:
    fade = int(1.2 * RATE)
    total = count + fade
    result = np.zeros((count, channels) if channels > 1 else count)
    for channel in range(channels):
        raw = filtered_noise(total, low, high, rng)
        loop = raw[:count].copy()
        fade_in = np.sqrt(np.linspace(0.0, 1.0, fade))
        fade_out = np.sqrt(np.linspace(1.0, 0.0, fade))
        loop[:fade] = raw[:fade] * fade_in + raw[count:count + fade] * fade_out
        if channels > 1:
            result[:, channel] = loop
        else:
            result[:] = loop
    return result


def ambient_loop() -> np.ndarray:
    rng = np.random.default_rng(1001)
    duration = 16.0
    count = int(duration * RATE)
    t = np.arange(count) / RATE
    left = np.zeros(count)
    right = np.zeros(count)
    cycles = duration
    for freq, gain, phase in ((55.0, 0.22, 0.0), (82.5, 0.12, 1.3), (110.0, 0.09, 2.1),
                              (27.5, 0.16, 0.4)):
        cycles_exact = round(freq * duration) / duration
        wave = np.sin(2 * np.pi * cycles_exact * t + phase)
        left += wave * gain * (0.82 + 0.18 * np.sin(2 * np.pi * 3 * t / duration + phase))
        right += wave * gain * (0.82 + 0.18 * np.sin(2 * np.pi * 4 * t / duration + phase + 0.8))
    air = seamless_noise(count, 65, 520, rng, channels=2)
    air *= 0.060
    slow_motion = 0.5 + 0.5 * np.sin(2 * np.pi * t / duration - 0.6)
    output = np.column_stack((left + air[:, 0] + slow_motion * 0.012,
                              right + air[:, 1] + np.roll(slow_motion, 419) * 0.012))
    return finish(output, 0.56, 1.15, 0.0)


def smooth_envelope(count: int, attack: float, release: float) -> np.ndarray:
    """长起音、长收尾，避免短促瞬态被战斗音效掩成枪声。"""
    envelope = np.ones(count, dtype=np.float64)
    attack_count = min(count, max(1, int(attack * RATE)))
    release_count = min(count, max(1, int(release * RATE)))
    envelope[:attack_count] = 0.5 - 0.5 * np.cos(np.pi * np.arange(attack_count) / attack_count)
    envelope[-release_count:] = 0.5 + 0.5 * np.cos(np.pi * np.arange(release_count) / release_count)
    return envelope


def sustained_pad(freqs: tuple[float, ...], duration: float, attack: float,
                  release: float) -> np.ndarray:
    count = int(duration * RATE)
    t = np.arange(count, dtype=np.float64) / RATE
    wave = np.zeros(count)
    for freq in freqs:
        wave += np.sin(2 * np.pi * freq * t)
        wave += 0.08 * np.sin(2 * np.pi * freq * 2.0 * t + 0.4)
    return wave * smooth_envelope(count, attack, release) / max(1, len(freqs)) ** 0.5


def sustained_note(freq: float, duration: float, attack: float, release: float) -> np.ndarray:
    count = int(duration * RATE)
    t = np.arange(count, dtype=np.float64) / RATE
    wave = np.sin(2 * np.pi * freq * t)
    wave += 0.10 * np.sin(2 * np.pi * freq * 2.0 * t + 0.3)
    return wave * smooth_envelope(count, attack, release)


def music_loop() -> np.ndarray:
    """32 秒无打击乐氛围铺底，只有持续低音、慢和声与稀疏长音。"""
    duration = 32.0
    count = int(duration * RATE)
    t = np.arange(count, dtype=np.float64) / RATE
    output = np.zeros((count, 2), dtype=np.float64)
    for freq, gain, phase in ((55.0, 0.09, 0.0), (82.5, 0.06, 1.1), (110.0, 0.05, 2.0)):
        cycles = round(freq * duration) / duration
        wave = np.sin(2 * np.pi * cycles * t + phase)
        modulation = 0.80 + 0.20 * np.sin(2 * np.pi * 2.0 * t / duration + phase)
        output[:, 0] += wave * gain * modulation
        output[:, 1] += wave * gain * (0.80 + 0.20 * np.sin(
            2 * np.pi * 2.0 * t / duration + phase + 0.7))

    chords = (
        (146.83, 174.61, 220.0, 261.63),
        (130.81, 164.81, 196.0, 261.63),
        (174.61, 220.0, 261.63, 329.63),
        (164.81, 196.0, 246.94, 293.66),
    )
    upper_chords = (
        (293.66, 349.23, 440.0),
        (261.63, 329.63, 392.0),
        (349.23, 440.0, 523.25),
        (329.63, 392.0, 493.88),
    )
    for index, chord in enumerate(chords):
        pad = sustained_pad(chord, 12.0, 2.8, 3.6)
        add_wrapped(output, index * 8.0, pad, 0.20, math.sin(index * 1.1) * 0.22)
        upper = sustained_pad(upper_chords[index], 12.0, 3.0, 3.8)
        add_wrapped(output, index * 8.0, upper, 0.055, math.sin(index * 0.9 + 0.6) * 0.30)

    melody = (329.63, 293.66, 261.63, 293.66)
    for index, freq in enumerate(melody):
        note = sustained_note(freq, 8.0, 2.5, 3.0)
        add_wrapped(output, index * 8.0, note, 0.10, math.sin(index * 0.9) * 0.30)

    output = reflections(output, 0.10)
    return finish(output, 0.50, 1.05, 0.0)


def write_wav(name: str, data: np.ndarray, metrics: dict) -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    target = OUTPUT / (name + ".wav")
    clipped = int(np.sum(np.abs(data) >= 0.999))
    peak = float(np.max(np.abs(data)))
    rms = float(np.sqrt(np.mean(data ** 2)))
    dc = float(np.max(np.abs(np.mean(data, axis=0))))
    pcm = np.clip(data, -1.0, 1.0)
    pcm = np.round(pcm * 32767.0).astype(np.int16)
    wavfile.write(target, RATE, pcm)
    metrics[name] = {
        "duration_seconds": round(data.shape[0] / RATE, 4),
        "channels": 1 if data.ndim == 1 else int(data.shape[1]),
        "peak": round(peak, 5),
        "rms": round(rms, 5),
        "dc_offset": round(dc, 7),
        "clipped_samples": clipped,
        "bytes": target.stat().st_size,
    }
    print(f"生成 {name}: {metrics[name]['duration_seconds']} 秒，峰值 {peak:.3f}，RMS {rms:.3f}")


def main() -> None:
    metrics: dict = {}
    clips = {
        "rifle_shot": weapon_shot("rifle", 301),
        "pistol_shot": weapon_shot("pistol", 302),
        "shotgun_shot": weapon_shot("shotgun", 303),
        "rail_shot": weapon_shot("rail", 304),
        "enemy_shot": weapon_shot("enemy", 305),
        "hit": hit_sound(False),
        "headshot": hit_sound(True),
        "reload": reload_sound(),
        "ability": ability_sound(),
        "pickup": pickup_sound(),
        "hurt": hurt_sound(),
        "warning": warning_sound(),
        "victory": victory_sound(),
        "defeat": defeat_sound(),
        "ambient_industrial_loop": ambient_loop(),
        "music_combat_loop": music_loop(),
    }
    for name, data in clips.items():
        write_wav(name, data, metrics)
    METRICS.parent.mkdir(parents=True, exist_ok=True)
    METRICS.write_text(json.dumps(metrics, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"音频指标输出：{METRICS}")


if __name__ == "__main__":
    main()
