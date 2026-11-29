"""Original procedural loops for the underground facility."""
from pathlib import Path
import wave
import numpy as np

out = Path(__file__).resolve().parents[2] / "Assets/Audio/Chapter2"
rng = np.random.default_rng(519)
sample_rate = 24000
t = np.arange(12 * sample_rate) / sample_rate
noise = rng.normal(0, 1, len(t))
low = np.convolve(noise, np.hanning(93)/46, mode="same")
mid = np.convolve(noise, np.hanning(13)/6, mode="same") - low
tone = lambda hz: np.sin(t * 2 * np.pi * hz)
for name, values in {
    "Facility_Airflow": low * (.28 + .09 * tone(.37)) + .04 * tone(51) + .015 * tone(99),
    "Facility_Electrical": .055 * tone(100) + .025 * tone(200) + mid * (.035 + .021 * tone(.55)),
    "Lift_Rail_Load": .09 * tone(34) + .035 * tone(68) + low*.49 + mid * (.125 + .06 * tone(4.5)),
}.items():
    size = 6000
    blend = np.linspace(0, 1, size)
    values[:size] = values[-size:] * (1 - blend) + values[:size] * blend
    values = values[:-size]
    with wave.open(str(out / (name + ".wav")), "wb") as file:
        file.setparams((1, 2, sample_rate, len(values), "NONE", "not compressed"))
        file.writeframes(np.round(np.clip(values, -.9, .9) * 32767).astype("<i2").tobytes())
