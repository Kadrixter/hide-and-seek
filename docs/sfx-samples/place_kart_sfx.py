"""Puts the picked go-kart sound samples into the game.

    python place_kart_sfx.py idle=3 high=3 skid=kart_skid2_5 bump=4 start=1 stop=4

Each argument is name=N (variant N of kart-1207/kart_<name>[_loop]_N.mp3) or name=<file stem> for a sample with
another name. The mp3 is decoded with Tools/ffmpeg.exe to 44.1 kHz mono, the encoder padding is cut off; loops get
their seam cross-faded (the tail blended into the head) and are levelled by RMS, one-shots get short fades and are
peak-normalised. Output: Assets/_Project/Audio/Resources/KartSfx/<kart_*>.wav (16 bit), read by KartSounds.Rec.
"""
import os
import subprocess
import sys
import wave

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FFMPEG = os.path.join(ROOT, "Tools", "ffmpeg.exe")
SRC = os.path.join(ROOT, "docs", "sfx-samples", "kart-1207")
DST = os.path.join(ROOT, "Assets", "_Project", "Audio", "Resources", "KartSfx")
RATE = 44100
# name -> (source prefix, output file, is a loop)
KINDS = {
    "idle": ("kart_idle_loop", "kart_idle_loop", True),
    "high": ("kart_high_loop", "kart_high_loop", True),
    "skid": ("kart_skid_loop", "kart_skid_loop", True),
    "bump": ("kart_bump", "kart_bump", False),
    "start": ("kart_start", "kart_start", False),
    "stop": ("kart_stop", "kart_stop", False),
}


def decode(path):
    raw = subprocess.run([FFMPEG, "-v", "error", "-i", path, "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)


def trim(d, thr):
    """Cuts leading / trailing samples under thr * peak (mp3 encoder delay and padding)."""
    loud = np.nonzero(np.abs(d) > thr * np.max(np.abs(d)))[0]
    return d[loud[0]:loud[-1] + 1] if len(loud) else d


def make_loop(d, fade=0.06):
    d = trim(d, 0.02)
    f = int(RATE * fade)
    body = d[:len(d) - f].copy()
    k = np.linspace(0.0, 1.0, f)
    # equal-power blend of the cut-off tail into the head: the end runs straight into the start
    body[:f] = body[:f] * np.sin(k * np.pi / 2) + d[len(d) - f:] * np.cos(k * np.pi / 2)
    rms = np.sqrt(np.mean(body ** 2))
    body *= 0.16 / max(rms, 1e-6)
    peak = np.max(np.abs(body))
    return body * (0.95 / peak) if peak > 0.95 else body


def make_shot(d):
    d = trim(d, 0.004)
    fi, fo = int(RATE * 0.004), int(RATE * 0.03)
    d = d.copy()
    d[:fi] *= np.linspace(0.0, 1.0, fi)
    d[-fo:] *= np.linspace(1.0, 0.0, fo)
    return d * (0.9 / max(np.max(np.abs(d)), 1e-6))


def seam(d):
    """Jump across the loop point relative to the typical sample-to-sample step (about 1 = inaudible)."""
    step = np.median(np.abs(np.diff(d))) + 1e-9
    return abs(d[0] - d[-1]) / step


def main():
    os.makedirs(DST, exist_ok=True)
    for arg in sys.argv[1:]:
        name, pick = arg.split("=")
        prefix, out, loop = KINDS[name]
        stem = f"{prefix}_{pick}" if pick.isdigit() else pick
        d = decode(os.path.join(SRC, stem + ".mp3"))
        d = make_loop(d) if loop else make_shot(d)
        pcm = np.clip(np.round(d * 32767.0), -32768, 32767).astype("<i2")
        path = os.path.join(DST, out + ".wav")
        with wave.open(path, "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(RATE)
            w.writeframes(pcm.tobytes())
        extra = f", seam {seam(d):.1f}" if loop else ""
        print(f"{out}.wav <- {stem}.mp3: {len(d) / RATE:.2f} s, peak {np.max(np.abs(d)):.2f}, rms {np.sqrt(np.mean(d ** 2)):.3f}{extra}")


if __name__ == "__main__":
    main()
