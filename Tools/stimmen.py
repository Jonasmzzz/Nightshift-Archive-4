"""Macht aus den gesprochenen Satzteilen die Aufnahmen im Spiel: durch die Tür, durch die Wand,
im Treppenhaus oder geflüstert. Aufruf (aus dem Projektordner):

    python Tools/stimmen.py <Arbeitsordner>

Erzeugt Assets/_Project/Resources/Stimmen/<id>.wav (22050 Hz, mono).
"""
import json
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

RATE = 22050
ROOT = Path(__file__).resolve().parent.parent
FOLDER = ROOT / "Assets/_Project/Resources/Stimmen"


def read(path):
    with wave.open(str(path), "rb") as w:
        rate, channels = w.getframerate(), w.getnchannels()
        data = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float64) / 32768
    if channels > 1:
        data = data.reshape(-1, channels).mean(axis=1)
    return resample(data, rate / RATE)


def resample(data, step):
    at = np.arange(0, len(data) - 1, step)
    return np.interp(at, np.arange(len(data)), data)


def trim(data):
    loud = np.nonzero(np.abs(data) > 0.01)[0]
    return data[max(0, loud[0] - 300):loud[-1] + 900] if len(loud) else data


def band(data, low, high):
    """Weicher Bandpass im Frequenzbereich."""
    size = len(data) + RATE
    spectrum = np.fft.rfft(data, size)
    f = np.fft.rfftfreq(size, 1 / RATE)
    gain = 1 / (1 + (f / high) ** 6)
    if low > 0:
        gain *= 1 - 1 / (1 + (f / low) ** 4)
    return np.fft.irfft(spectrum * gain, size)[:len(data)]


def room(data, seconds, wet, seed, slap=0.0):
    """Nachhall aus abklingendem Rauschen; "slap" ist ein einzelnes Echo (Treppenhaus)."""
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    tail = rng.standard_normal(n) * np.exp(-np.arange(n) / (RATE * seconds / 5))
    tail[: int(0.012 * RATE)] = 0
    tail /= np.sqrt(np.sum(tail ** 2))
    if slap > 0:
        tail[int(slap * RATE)] += 0.6
    size = len(data) + n
    echo = np.fft.irfft(np.fft.rfft(data, size) * np.fft.rfft(tail, size), size)
    dry = np.concatenate([data, np.zeros(n)])
    return dry * (1 - wet) + echo * wet


def whisper(data, seed):
    """Die Stimmbänder weg, nur der Hauch: gleiche Klangfarbe, zufällige Phasen."""
    rng = np.random.default_rng(seed)
    size, hop = 512, 128
    window = np.hanning(size)
    padded = np.concatenate([np.zeros(size), data, np.zeros(size)])
    out = np.zeros_like(padded)
    smooth = np.ones(9) / 9
    for start in range(0, len(padded) - size, hop):
        magnitude = np.abs(np.fft.rfft(padded[start:start + size] * window))
        envelope = np.convolve(magnitude, smooth, mode="same")
        phase = np.exp(2j * np.pi * rng.random(len(envelope)))
        out[start:start + size] += np.fft.irfft(envelope * phase) * window
    return out[size:-size]


def shape(data, klang, seed):
    if klang == "tuer":       # tiefer, dumpf durchs Holz, dicht dran
        data = resample(data, 0.88)
        data = band(data, 70, 1700) + band(data, 0, 300) * 0.5
        data = np.tanh(data / np.max(np.abs(data)) * 1.6)
        return room(data, 0.35, 0.16, seed), 0.8
    if klang == "wand":       # nur noch Murmeln
        return room(band(data, 90, 720), 0.45, 0.3, seed), 0.55
    if klang == "treppe":     # Telefonat zwei Etagen tiefer
        data = resample(data, 0.93)
        return room(band(data, 220, 2600), 1.6, 0.42, seed, slap=0.11), 0.65
    if klang == "fluester":
        data = band(whisper(data, seed), 350, 6500)
        return room(data, 0.9, 0.22, seed), 0.6
    raise ValueError(klang)


def write(path, data, peak):
    data = data / max(1e-9, np.max(np.abs(data))) * peak
    fade = int(0.02 * RATE)
    data[:fade] *= np.linspace(0, 1, fade)
    data[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((data * 32767).astype(np.int16).tobytes())


def main():
    work = Path(sys.argv[1]).resolve()
    table = FOLDER / "stimmen.json"
    subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(ROOT / "Tools/stimmen.ps1"),
                    str(table), str(work)], check=True)
    for number, line in enumerate(json.loads(table.read_text(encoding="utf-8"))["lines"]):
        parts = []
        for i in range(len(line["parts"])):
            parts.append(trim(read(work / f"{line['id']}_{i}.wav")))
            parts.append(np.zeros(int(0.55 * RATE)))
        data, peak = shape(np.concatenate(parts[:-1]), line["klang"], number + 11)
        write(FOLDER / f"{line['id']}.wav", data, peak)
        print(f"{line['id']:16} {len(data) / RATE:4.1f} s")


if __name__ == "__main__":
    main()
