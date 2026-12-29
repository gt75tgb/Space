"""Makes the sound files of the game. Run it from anywhere:

    python tools/make_sounds.py            all of them
    python tools/make_sounds.py buy sell   only these

Menus go to audio/ui and fights to audio/fight.

It needs nothing besides Python. Every sound is a function below that returns a
list of samples from -1 to 1, so change the numbers there and run it again. The
game is slow paced, so sounds are low, soft and a bit heavy.
"""
import math
import multiprocessing
import os
import random
import struct
import sys
import wave

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "audio")

# ---------------------------------------------------------------- Building blocks


def length(seconds):
    return int(seconds * RATE)


def tone(freq, seconds, decay=0.0, attack=0.003, shape="sine", bend=0.0, level=1.0):
    """One note. Decay is how many seconds until it is about a third as loud, and
    0 keeps it. Bend changes the pitch over its length, in octaves."""
    out, phase = [], 0.0
    n = length(seconds)
    for i in range(n):
        t = i / RATE
        phase += freq * 2 ** (bend * i / n) / RATE
        p = phase % 1.0
        if shape == "sine":
            v = math.sin(2 * math.pi * p)
        elif shape == "triangle":
            v = 4 * abs(p - 0.5) - 1
        else:
            v = 2 * p - 1
        gain = min(t / attack, 1.0) * (math.exp(-t / decay) if decay else 1.0)
        # Never ends with a click
        gain *= min((n - i) / length(0.008), 1.0)
        out.append(v * gain * level)
    return out


def bell(freq, seconds, decay, level=1.0):
    """A soft note with a bit of metal in it."""
    return mix(
        tone(freq, seconds, decay, level=level),
        tone(freq * 2.01, seconds, decay * 0.5, level=level * 0.35),
        tone(freq * 3.02, seconds, decay * 0.25, level=level * 0.15),
    )


def noise(seconds, decay=0.0, attack=0.002, level=1.0, seed=1):
    source = random.Random(seed)
    n = length(seconds)
    return [
        source.uniform(-1, 1) * level * min(i / RATE / attack, 1.0)
        * (math.exp(-i / RATE / decay) if decay else 1.0) * min((n - i) / length(0.008), 1.0)
        for i in range(n)
    ]


def lowpass(samples, cutoff, passes=2):
    """Cutoff is a number, or a function of the time from 0 to 1."""
    n = len(samples)
    for _ in range(passes):
        out, y = [], 0.0
        for i, x in enumerate(samples):
            c = cutoff(i / n) if callable(cutoff) else cutoff
            a = 1 - math.exp(-2 * math.pi * c / RATE)
            y += a * (x - y)
            out.append(y)
        samples = out
    return samples


def highpass(samples, cutoff):
    low = lowpass(samples, cutoff, 1)
    return [x - y for x, y in zip(samples, low)]


def mix(*parts):
    """Parts are sounds, or (seconds until it starts, sound)."""
    parts = [p if isinstance(p, tuple) else (0.0, p) for p in parts]
    out = [0.0] * max(length(at) + len(s) for at, s in parts)
    for at, s in parts:
        start = length(at)
        for i, v in enumerate(s):
            out[start + i] += v
    return out


def swell(samples, peak):
    """Gets louder until peak, a part from 0 to 1, and then quieter."""
    n = len(samples)
    return [
        v * math.sin(math.pi / 2 * (i / n / peak if i / n < peak else (1 - i / n) / (1 - peak))) ** 1.5
        for i, v in enumerate(samples)
    ]


def room(samples, amount=0.25, seconds=0.35):
    """A small metal room around it."""
    tail = length(seconds)
    dry = samples + [0.0] * tail
    wet = [0.0] * len(dry)
    for delay, gain in ((0.0297, 0.62), (0.0371, 0.58), (0.0411, 0.55), (0.0437, 0.52)):
        d = length(delay)
        line = [0.0] * len(dry)
        for i in range(len(dry)):
            line[i] = dry[i] + (line[i - d] * gain if i >= d else 0.0)
            wet[i] += line[i] - dry[i]
    wet = lowpass(wet, 2200, 1)
    n = len(dry)
    return [(x + y * amount * 0.5) * min((n - i) / length(0.05), 1.0) for i, (x, y) in enumerate(zip(dry, wet))]


# ---------------------------------------------------------------- Menus and screens
# Name: (loudest sample, sound)


def hover():
    return 0.10, lowpass(tone(620, 0.035, 0.009, bend=-0.3), 2500)


def click():
    return 0.34, room(mix(
        tone(260, 0.09, 0.022, attack=0.001, bend=-0.8),
        lowpass(noise(0.02, 0.004, level=0.5), 3500),
    ), 0.12, 0.10)


def denied():
    thud = lowpass(tone(128, 0.12, 0.06, shape="triangle", bend=-0.15), 900)
    return 0.42, room(mix(thud, (0.11, [v * 0.9 for v in lowpass(tone(108, 0.16, 0.07, shape="triangle", bend=-0.2), 800)])), 0.12, 0.12)


def popup_open():
    return 0.30, room(mix(
        tone(196, 0.16, 0.07, attack=0.02, bend=0.5),
        tone(294, 0.16, 0.06, attack=0.03, bend=0.5, level=0.45),
        swell(lowpass(noise(0.16, level=0.35), lambda t: 600 + 2200 * t), 0.5),
    ), 0.2, 0.18)


def popup_close():
    return 0.26, room(mix(
        tone(277, 0.14, 0.05, attack=0.008, bend=-0.6),
        tone(415, 0.14, 0.04, attack=0.008, bend=-0.6, level=0.4),
        swell(lowpass(noise(0.14, level=0.3), lambda t: 2400 - 1900 * t), 0.3),
    ), 0.18, 0.15)


def ready():
    return 0.40, room(mix(bell(220, 0.35, 0.12), (0.09, bell(330, 0.45, 0.16))), 0.3, 0.35)


def all_ready():
    return 0.50, room(mix(
        bell(220, 0.5, 0.16),
        (0.10, bell(330, 0.5, 0.18)),
        (0.20, bell(440, 0.8, 0.26)),
        (0.20, tone(110, 0.7, 0.25, attack=0.02, level=0.7)),
    ), 0.35, 0.5)


def equip():
    def latch(level, seed):
        return mix(
            tone(82, 0.16, 0.05, attack=0.001, bend=-0.5, level=level),
            tone(410, 0.10, 0.022, attack=0.001, level=level * 0.30),
            tone(667, 0.09, 0.016, attack=0.001, level=level * 0.22),
            tone(1130, 0.07, 0.010, attack=0.001, level=level * 0.14),
            lowpass(noise(0.05, 0.010, level=level * 0.5, seed=seed), 2600),
        )
    return 0.55, room(mix(latch(0.7, 2), (0.12, latch(1.0, 3))), 0.28, 0.3)


def buy():
    return 0.50, room(mix(
        tone(98, 0.20, 0.07, attack=0.002, bend=-0.4, level=0.9),
        (0.02, bell(392, 0.35, 0.10, 0.55)),
        (0.10, bell(587, 0.50, 0.16, 0.50)),
    ), 0.3, 0.35)


def sell():
    return 0.42, room(mix(
        bell(587, 0.30, 0.08, 0.55),
        (0.08, bell(440, 0.35, 0.10, 0.55)),
        (0.16, bell(294, 0.45, 0.14, 0.6)),
    ), 0.28, 0.3)


def reward():
    return 0.52, room(mix(
        tone(110, 1.2, 0.45, attack=0.03, level=0.8),
        bell(220, 1.0, 0.35, 0.7),
        (0.10, bell(277, 1.0, 0.36, 0.55)),
        (0.20, bell(330, 1.1, 0.40, 0.55)),
        (0.32, bell(440, 1.3, 0.50, 0.5)),
    ), 0.4, 0.7)


def travel():
    rush = lowpass(noise(1.5, level=1.0, seed=5), lambda t: 180 + 2600 * math.sin(math.pi * min(t * 1.15, 1.0)) ** 2)
    return 0.60, room(mix(
        swell([v * 1.6 for v in rush], 0.55),
        swell(tone(48, 1.5, bend=1.1, level=0.9), 0.6),
        swell(lowpass(tone(96, 1.5, shape="saw", bend=1.0, level=0.35), 500), 0.6),
        (1.05, tone(62, 0.5, 0.16, attack=0.004, bend=-0.6, level=0.8)),
    ), 0.3, 0.6)


def countdown():
    return 0.42, room(mix(
        tone(330, 0.20, 0.07, attack=0.004),
        tone(165, 0.20, 0.08, attack=0.004, level=0.6),
    ), 0.25, 0.25)


def fight_start():
    horn = lowpass(mix(
        tone(82.4, 1.3, 0.6, attack=0.03, shape="saw", level=0.5),
        tone(123.5, 1.3, 0.55, attack=0.04, shape="saw", level=0.35),
        tone(82.9, 1.3, 0.6, attack=0.03, shape="saw", level=0.5),
    ), lambda t: 1300 * (1 - t) ** 2 + 180)
    return 0.72, room(mix(
        horn,
        tone(55, 0.8, 0.25, attack=0.002, bend=-0.4, level=1.0),
        lowpass(noise(0.4, 0.07, level=0.7, seed=7), 900),
    ), 0.35, 0.7)


def event_opens():
    return 0.44, room(mix(lowpass(crack(0.25, 0.08, 1800, 0.7, 140), 1500), (0.05, bell(294, 0.9, 0.3, 0.7)), (0.22, bell(440, 1.0, 0.35, 0.5))), 0.45, 0.8)


def event_good():
    return 0.48, room(mix(bell(330, 0.6, 0.18), (0.12, bell(415, 0.6, 0.18, 0.9)), (0.24, bell(494, 0.9, 0.3, 0.9))), 0.4, 0.6)


def event_bad():
    return 0.56, room(mix(tone(165, 0.7, 0.25, shape="triangle"), (0.0, thump(60, 0.8, 0.25, 1.0)), (0.22, tone(139, 1.0, 0.35, shape="triangle"))), 0.45, 0.7)


def unlock():
    # Slam and Burst in UnlockPopup.cs are the same moments
    slam, burst = 0.5, 1.15
    rise = burst - slam
    return 0.60, room(mix(
        (0.05, rush(slam - 0.05, 150, 1100, 0.9, 41, 0.9)),
        (slam, thump(66, 0.45, 0.13, 1.2)),
        (slam, clank(0.45, 0.6, 0.06)),
        (slam, swell(tone(110, rise, bend=1.6, level=0.5), 0.9)),
        (slam, rush(rise, 300, 3200, 0.9, 42, 0.8)),
        (burst, thump(55, 0.9, 0.3, 1.3, -0.5)),
        (burst, scale(crack(0.5, 0.1, 2200, 1.0, 43), 0.7)),
        (burst, bell(220, 1.4, 0.5, 0.7)),
        (burst + 0.02, bell(330, 1.4, 0.5, 0.6)),
        (burst + 0.10, bell(440, 1.4, 0.5, 0.55)),
        (burst + 0.20, bell(554, 1.4, 0.5, 0.45)),
        (burst + 0.32, bell(659, 1.6, 0.6, 0.45)),
    ), 0.4, 0.8)


def radio():
    return 0.30, mix(lowpass(crack(0.05, 0.02, 2600, 0.8, 130), 2200), (0.04, tone(880, 0.07, 0.03, level=0.5)), (0.12, tone(1175, 0.08, 0.03, level=0.45)))


def ping():
    return 0.46, room(mix(bell(784, 0.5, 0.14), (0.09, bell(1047, 0.6, 0.18, 0.8))), 0.35, 0.45)


UI = (hover, click, popup_close, popup_open, denied, ready, all_ready, equip, sell, buy,
      reward, travel, countdown, fight_start, ping, radio, event_opens, event_good, event_bad, unlock)

# ---------------------------------------------------------------- Fights: building blocks


def scale(samples, level):
    return [v * level for v in samples]


def drive(samples, amount):
    """Rounds off the peaks, which sounds fuller and heavier."""
    return [math.tanh(v * amount) for v in samples]


def thump(freq, seconds, decay, level=1.0, bend=-0.8):
    """The weight behind a shot."""
    return tone(freq, seconds, decay, attack=0.001, bend=bend, level=level)


def crack(seconds, decay, cutoff, level=1.0, seed=1):
    return lowpass(noise(seconds, decay, attack=0.0006, level=level, seed=seed), cutoff)


def clank(level=1.0, deep=1.0, decay=0.05):
    """Metal on metal."""
    return mix(*[
        tone(f * deep, decay * 5, decay / (1 + i * 0.5), attack=0.001, level=level * g)
        for i, (f, g) in enumerate(((290, 0.5), (477, 0.4), (731, 0.3), (1063, 0.18), (1571, 0.1)))
    ])


def rush(seconds, low, high, peak, seed=1, level=1.0):
    """Air or gas that streams by."""
    return scale(swell(lowpass(noise(seconds, seed=seed), lambda t: low + (high - low) * math.sin(math.pi * t)), peak), level)


def wobble(samples, speed, depth):
    return [v * (1 - depth * (0.5 + 0.5 * math.sin(2 * math.pi * speed * i / RATE))) for i, v in enumerate(samples)]


def loop(parts, seconds=2.0):
    """Waves that fit into the length a whole number of times, and noise that
    fades into its own start, so that nobody hears where it begins again."""
    n = length(seconds)
    out = [0.0] * n
    for kind, freq, level in parts:
        if kind == "noise":
            over = length(0.25)
            raw = lowpass(noise(seconds + 0.25, attack=0.0001, seed=int(freq)), freq)[: n + over]
            raw += [0.0] * (n + over - len(raw))
            for i in range(n):
                fade = min(i / over, 1.0)
                # What comes after the end is faded in over the beginning
                out[i] += level * (raw[i] * fade + (raw[n + i] * (1 - fade) if i < over else 0.0))
        else:
            whole = round(freq * seconds) / seconds
            for i in range(n):
                p = (whole * i / RATE) % 1.0
                v = math.sin(2 * math.pi * p) if kind == "sine" else 4 * abs(p - 0.5) - 1 if kind == "triangle" else 2 * p - 1
                out[i] += level * v
    return out


def around(samples, cutoff):
    """A lowpass for loops. Goes around twice, so that the end fits the start."""
    return lowpass(samples + samples, cutoff, 1)[len(samples):]


def boom(seconds, decay, sub, cutoff, seed):
    body = lowpass(noise(seconds, decay, attack=0.001, seed=seed), lambda t: 120 + cutoff * (1 - t) ** 3)
    return room(drive(mix(scale(body, 2.6), thump(sub, seconds * 0.8, decay * 0.9, 1.1, bend=-1.0),
                          crack(0.06, 0.012, 4200, 0.5, seed + 1)), 1.3), 0.35, 0.5)


# ---------------------------------------------------------------- Weapons that the player aims


def gun_kinetic():
    return 0.70, room(drive(mix(crack(0.16, 0.035, 2400, 2.0, 11), thump(84, 0.24, 0.07, 1.1), clank(0.18, 0.9, 0.02)), 1.5), 0.25, 0.3)


def gun_plasma_caster():
    gurgle = wobble(tone(250, 0.45, 0.16, 0.004, "triangle", -1.1), 31, 0.6)
    return 0.64, room(drive(mix(gurgle, scale(crack(0.35, 0.10, 900, 1.6, 12), 0.8), thump(70, 0.35, 0.12)), 1.2), 0.3, 0.35)


def gun_scatter():
    return 0.78, room(drive(mix(crack(0.35, 0.075, 2000, 2.4, 13), (0.012, crack(0.25, 0.05, 3200, 1.0, 14)), thump(62, 0.35, 0.12, 1.3)), 1.6), 0.32, 0.45)


def gun_gatling():
    return 0.46, drive(mix(crack(0.09, 0.018, 2600, 1.8, 15), thump(118, 0.10, 0.03, 0.8)), 1.3)


def gun_arc():
    source = random.Random(16)
    gates, value = [], 0.0
    for i in range(length(0.38)):
        if i % 190 == 0:
            value = source.random() ** 2
        gates.append(value)
    sparks = highpass([v * g for v, g in zip(noise(0.38, 0.13, seed=17), gates)], 900)
    return 0.60, room(mix(scale(sparks, 1.5), scale(lowpass(tone(100, 0.38, 0.14, shape="saw"), 700), 0.9), thump(75, 0.25, 0.07, 0.7)), 0.25, 0.3)


def gun_burst():
    # A short, bright blip with a little fizz behind it
    blip = tone(1250, 0.09, 0.025, shape="triangle", bend=-0.9, level=0.9)
    fizz = highpass(noise(0.07, 0.02, seed=141), 2500)
    return 0.42, room(mix(blip, scale(fizz, 0.5), thump(150, 0.06, 0.02, 0.4)), 0.2, 0.25)


def gun_flak():
    return 0.72, room(drive(mix(crack(0.25, 0.05, 1500, 2.0, 18), thump(68, 0.34, 0.11, 1.3), clank(0.3, 0.8, 0.035)), 1.5), 0.3, 0.4)


def gun_rocket():
    return 0.70, room(mix(thump(72, 0.3, 0.1, 1.0), (0.02, rush(1.0, 250, 1900, 0.22, 19, 1.7)), crack(0.08, 0.02, 2000, 0.9, 20)), 0.3, 0.4)


def gun_burst_rocket():
    # Three of them come quickly, so each is shorter and quieter than the big rocket
    return 0.52, room(mix(thump(98, 0.16, 0.05, 0.9), (0.01, rush(0.5, 350, 2300, 0.13, 151, 1.7)), crack(0.05, 0.014, 2600, 0.8, 152)), 0.22, 0.3)


def gun_swarm():
    pops = [(0.045 * i, mix(scale(rush(0.28, 400, 2300, 0.25, 21 + i), 0.75), thump(150 + 9 * (i % 3), 0.09, 0.025, 0.45))) for i in range(9)]
    return 0.60, room(mix(*pops), 0.25, 0.3)


def gun_mortar():
    return 0.72, room(mix(thump(150, 0.45, 0.13, 1.3, -1.6), scale(crack(0.3, 0.07, 800, 1.6, 31), 0.8), (0.03, clank(0.12, 0.6, 0.05))), 0.35, 0.45)


def gun_railgun():
    snap = mix(highpass(crack(0.10, 0.018, 9000, 1.3, 32), 700), lowpass(tone(1900, 0.22, 0.05, 0.0005, "saw", -3.6, 0.7), 4200))
    return 0.85, room(drive(mix(snap, thump(52, 0.9, 0.28, 1.5, -0.5), scale(crack(0.6, 0.16, 500, 2.2, 33), 0.8)), 1.5), 0.45, 0.8)


def gun_torpedo():
    return 0.76, room(mix(clank(0.5, 0.55, 0.07), thump(58, 0.5, 0.16, 1.2), (0.12, rush(1.3, 140, 800, 0.3, 34, 2.4))), 0.35, 0.5)


def gun_proton():
    # The launch, and a whine that keeps climbing like the torpedo does
    whine = swell(tone(170, 1.5, 0.9, 0.05, "triangle", 1.3, 0.5), 0.55)
    return 0.70, room(mix(clank(0.35, 0.7, 0.05), thump(82, 0.4, 0.12, 1.1), (0.08, rush(1.4, 260, 2100, 0.6, 38, 1.6)), (0.08, lowpass(whine, 1800))), 0.3, 0.45)


def gun_sun():
    roar = scale(swell(lowpass(noise(1.3, seed=35), lambda t: 160 + 520 * math.sin(math.pi * t)), 0.25), 2.6)
    return 0.80, room(drive(mix(roar, swell(tone(55, 1.3, bend=0.4), 0.2), thump(48, 0.6, 0.2, 1.2)), 1.3), 0.4, 0.6)


# ---------------------------------------------------------------- Small weapons, all of them quiet


def gun_pulse():
    return 0.30, lowpass(tone(560, 0.10, 0.028, 0.001, "triangle", -1.2), 2400)


def gun_point_defense():
    return 0.24, mix(crack(0.04, 0.008, 3000, 1.5, 41), thump(190, 0.05, 0.014, 0.5))


def gun_light_flak():
    return 0.34, mix(crack(0.10, 0.02, 1700, 1.6, 42), thump(130, 0.13, 0.035, 0.9))


def gun_needle():
    return 0.30, mix(tone(980, 0.08, 0.018, 0.0008, bend=-0.6, level=0.7), crack(0.04, 0.007, 4200, 0.9, 43), thump(170, 0.07, 0.02, 0.5))


def gun_ion():
    return 0.30, wobble(lowpass(tone(390, 0.16, 0.05, 0.002, "saw", -0.7), 1700), 47, 0.7)


def gun_echo():
    # A tuning fork that is hardly touched
    return 0.28, room(mix(lowpass(tone(620, 0.22, 0.07, 0.002, "triangle", -0.25), 2200), tone(1240, 0.18, 0.05, level=0.25)), 0.2, 0.25)


def gun_echo_cannon():
    fork = mix(tone(310, 0.8, 0.22, 0.002, "triangle", -0.12, 0.9), tone(775, 0.6, 0.14, level=0.3), tone(313, 0.8, 0.22, level=0.4))
    return 0.62, room(drive(mix(fork, thump(78, 0.3, 0.09, 1.1), scale(crack(0.12, 0.03, 1400, 1.2, 161), 0.7)), 1.2), 0.35, 0.5)


def gun_echo_battery():
    fork = mix(tone(155, 1.4, 0.42, 0.003, "triangle", -0.1, 1.0), tone(388, 1.0, 0.25, level=0.35), tone(157, 1.4, 0.42, level=0.5))
    return 0.80, room(drive(mix(fork, thump(50, 0.7, 0.2, 1.3), scale(crack(0.3, 0.07, 900, 1.6, 162), 0.8)), 1.3), 0.45, 0.8)


def caretaker_tick():
    # A big clock
    return 0.30, room(mix(crack(0.03, 0.008, 2600, 0.8, 171), tone(980, 0.07, 0.018, level=0.4), thump(150, 0.06, 0.02, 0.6)), 0.25, 0.3)


def caretaker_hand():
    return 0.62, room(drive(mix(crack(0.12, 0.03, 1500, 1.2, 172), thump(90, 0.35, 0.09, 1.1), tone(420, 0.3, 0.07, level=0.35)), 1.3), 0.3, 0.5)


def caretaker_mark():
    # A bell, far away
    return 0.40, room(mix(tone(523, 1.2, 0.35, 0.01, level=0.6), tone(1318, 0.8, 0.2, level=0.25)), 0.5, 0.8)


def caretaker_beam():
    # Quiet while it only shows where, and then as long as the beam swings
    hum = mix(tone(116, 3.0, 0.0, 0.05, "saw", -0.12, 0.7), tone(174, 3.0, 0.0, 0.05, "saw", -0.12, 0.35))
    return 0.42, mix((0.0, tone(700, 0.5, 0.18, 0.02, level=0.2)), (0.8, wobble(lowpass(hum, 1100), 5, 0.35)))


def gun_battery():
    shots = [(0.07 * i, mix(thump(74 - 5 * i, 0.6, 0.18, 1.2, -0.9), crack(0.25, 0.05, 1500, 1.4, 110 + i))) for i in range(3)]
    return 0.84, room(drive(mix(*shots, (0.2, clank(0.14, 0.5, 0.06))), 1.4), 0.4, 0.6)


def gun_storm():
    crackle = wobble(highpass(noise(0.7, 0.2, 0.001, seed=113), 1500), 31, 0.9)
    return 0.78, room(drive(mix(scale(crackle, 0.8), tone(720, 0.5, 0.12, 0.001, "saw", -2.6, 0.5), thump(56, 0.7, 0.2, 1.1)), 1.3), 0.45, 0.7)


def gun_rift():
    return 0.56, room(mix(thump(96, 0.3, 0.09, 0.9, -0.8), (0.01, rush(0.6, 500, 1500, 0.15, 142, 1.1)), tone(330, 0.35, 0.1, bend=-1.4, level=0.3)), 0.3, 0.4)


def gun_rift_battery():
    return 0.68, room(mix(thump(66, 0.5, 0.15, 1.1, -0.8), (0.01, rush(0.9, 350, 1300, 0.2, 143, 1.3)), tone(220, 0.5, 0.14, bend=-1.4, level=0.3)), 0.4, 0.5)


def gun_nova():
    crackle = wobble(highpass(noise(0.8, 0.22, 0.001, seed=151), 1600), 27, 0.9)
    return 0.76, room(drive(mix(thump(54, 0.7, 0.2, 1.3, -0.7), scale(crackle, 0.55), (0.01, rush(0.8, 300, 1100, 0.18, 152, 1.2)), tone(180, 0.6, 0.18, bend=-1.2, level=0.4)), 1.3), 0.4, 0.6)


def gun_drone_bay():
    return 0.60, room(mix(clank(0.45, 0.6, 0.06), (0.10, rush(0.6, 250, 1500, 0.2, 114, 1.1)), (0.12, tone(150, 0.5, 0.18, 0.02, "triangle", 1.0, 0.6))), 0.3, 0.4)


def gun_salvo():
    return 0.56, room(mix(thump(105, 0.26, 0.07, 1.2), crack(0.12, 0.025, 2100, 1.4, 115)), 0.25, 0.3)


def gun_mine_launcher():
    return 0.50, room(mix(clank(0.4, 0.8, 0.04), thump(95, 0.3, 0.08, 0.9), (0.16, bell(392, 0.25, 0.07, 0.35))), 0.3, 0.35)


def gun_harpoon():
    return 0.66, room(mix(thump(88, 0.35, 0.1, 1.2), crack(0.1, 0.02, 2600, 1.1, 116), (0.03, clank(0.3, 1.1, 0.05)), (0.05, rush(0.4, 600, 2200, 0.2, 117, 0.6))), 0.3, 0.4)


def gun_spitter():
    return 0.28, mix(lowpass(tone(300, 0.16, 0.045, 0.004, "triangle", -1.5), 1500), scale(crack(0.1, 0.02, 1100, 1.0, 118), 0.6))


def gun_micro_missile():
    return 0.36, mix(thump(130, 0.12, 0.035, 0.7), scale(rush(0.45, 400, 2100, 0.2, 119), 0.9))


def gun_static():
    return 0.26, mix(wobble(highpass(noise(0.18, 0.05, 0.001, seed=120), 1800), 60, 0.9), tone(520, 0.12, 0.03, 0.001, "saw", -1.5, 0.3))


# ---------------------------------------------------------------- Beams, which go on as long as they fire


def beam_lance():
    return 0.50, around(drive(loop([("saw", 82, 0.5), ("saw", 82.5, 0.5), ("saw", 164, 0.25), ("noise", 1400, 0.9)]), 1.2), 1500)


def beam_cryo():
    return 0.40, loop([("sine", 330, 0.30), ("sine", 331.5, 0.30), ("sine", 660, 0.10), ("noise", 3200, 0.8), ("sine", 110, 0.3)])


def beam_laser():
    # A buzzing hum that pulses 6 times a second, which fits 2 s a whole number of times
    hum = loop([("triangle", 147, 0.40), ("saw", 220, 0.16), ("sine", 221.5, 0.25), ("sine", 441, 0.12), ("noise", 3000, 0.35)])
    return 0.30, around(wobble(hum, 6, 0.25), 2600)


def beam_nova():
    # The weapon makes it higher and louder while the ball grows
    hum = loop([("saw", 98, 0.30), ("saw", 98.5, 0.30), ("triangle", 196, 0.30), ("sine", 294, 0.15), ("noise", 1800, 0.5)])
    return 0.32, around(wobble(hum, 8, 0.3), 1900)


def beam_painter():
    return 0.16, loop([("sine", 523, 0.35), ("sine", 525, 0.35), ("sine", 1046, 0.08), ("noise", 2000, 0.15)])


def engine_loop():
    return 0.42, around(drive(loop([("triangle", 46, 0.8), ("sine", 69, 0.35), ("sine", 46.5, 0.5), ("noise", 260, 3.2)]), 1.2), 420)


# ---------------------------------------------------------------- Enemies


def enemy_gun():
    return 0.34, mix(lowpass(tone(330, 0.12, 0.035, 0.001, "saw", -1.5, 0.8), 1500), crack(0.05, 0.012, 1400, 0.9, 51))


def enemy_cannon():
    return 0.50, room(drive(mix(crack(0.2, 0.045, 1100, 2.0, 52), thump(80, 0.25, 0.08, 1.0)), 1.3), 0.2, 0.25)


def enemy_lance():
    return 0.70, room(drive(mix(lowpass(tone(1250, 0.35, 0.09, 0.0008, "saw", -3.0, 0.8), 3000), thump(64, 0.4, 0.13, 1.1), crack(0.1, 0.02, 3800, 0.8, 53)), 1.4), 0.35, 0.5)


def enemy_missile():
    return 0.40, mix(rush(0.6, 350, 2200, 0.2, 54, 1.4), thump(110, 0.14, 0.04, 0.5))


def enemy_torpedo():
    throb = [(0.17 * i, tone(96, 0.22, 0.08, 0.01, "triangle", 0.3)) for i in range(3)]
    return 0.60, room(mix(clank(0.3, 0.5, 0.06), rush(0.9, 120, 600, 0.3, 55, 1.8), *throb), 0.35, 0.4)


def mine_drop():
    return 0.32, room(mix(clank(0.5, 0.75, 0.035), (0.10, tone(220, 0.1, 0.04, level=0.4))), 0.25, 0.25)


# ---------------------------------------------------------------- Hits


def hit_shield():
    return 0.34, mix(bell(523, 0.22, 0.045, 0.6), tone(1180, 0.14, 0.03, level=0.25), highpass(crack(0.10, 0.025, 5200, 0.5, 61), 900))


def hit_armor():
    return 0.34, mix(clank(0.8, 1.0, 0.028), crack(0.05, 0.010, 2400, 0.8, 62))


def hit_hull():
    return 0.36, mix(crack(0.14, 0.035, 700, 2.4, 63), thump(120, 0.14, 0.04, 0.8))


def hurt_armor():
    return 0.62, room(mix(clank(0.9, 0.62, 0.06), thump(70, 0.25, 0.07, 1.0), crack(0.08, 0.02, 1600, 0.8, 64)), 0.35, 0.35)


def hurt_hull():
    return 0.74, room(drive(mix(thump(54, 0.45, 0.14, 1.4), crack(0.35, 0.09, 600, 2.6, 65), clank(0.35, 0.42, 0.10)), 1.4), 0.4, 0.5)


def bump():
    return 0.66, room(mix(thump(60, 0.35, 0.10, 1.2), clank(0.5, 0.5, 0.09), crack(0.2, 0.05, 900, 1.2, 66)), 0.4, 0.5)


# ---------------------------------------------------------------- Explosions and jumps


def explosion_small():
    return 0.50, boom(0.5, 0.10, 78, 2200, 71)


def explosion_medium():
    return 0.72, boom(0.95, 0.22, 58, 1900, 73)


def explosion_large():
    return 0.92, boom(1.7, 0.42, 42, 1700, 75)


def jump_warning():
    return 0.40, room(swell(mix(tone(240, 0.30, bend=1.0), scale(rush(0.30, 400, 2400, 0.7, 77), 0.7)), 0.75), 0.3, 0.3)


def jump():
    return 0.66, room(mix(scale(rush(0.35, 300, 3000, 0.85, 78), 1.2), (0.27, thump(66, 0.6, 0.18, 1.3)), (0.27, tone(380, 0.4, 0.10, bend=-1.5, level=0.4))), 0.4, 0.5)


def collect():
    return 0.46, room(mix(bell(392, 0.4, 0.12), (0.08, bell(523, 0.4, 0.14)), (0.16, bell(784, 0.5, 0.16, 0.7))), 0.3, 0.35)


# ---------------------------------------------------------------- Things in built arenas


def zap():
    # A live cable that sparks across a corridor
    source = random.Random(131)
    gates, value = [], 0.0
    for i in range(length(0.55)):
        if i % 140 == 0:
            value = source.random() ** 1.5
        gates.append(value)
    sparks = highpass([v * g for v, g in zip(noise(0.55, 0.2, seed=132), gates)], 1200)
    hum = lowpass(tone(60, 0.55, 0.25, shape="saw", level=0.8), 900)
    return 0.56, room(mix(scale(sparks, 1.6), hum, crack(0.08, 0.02, 3000, 1.2, 133)), 0.25, 0.3)


def hiss():
    # Coolant that streams out of a vent
    return 0.40, room(mix(swell(rush(1.6, 1200, 6000, 0.1, 134, 1.0), 0.1), (0.02, thump(70, 0.2, 0.06, 0.5))), 0.3, 0.4)


def door_shut():
    return 0.62, room(drive(mix(thump(52, 0.5, 0.14, 1.3, -0.4), clank(0.8, 0.45, 0.12), (0.05, clank(0.4, 0.8, 0.06))), 1.2), 0.45, 0.6)


def found():
    # Somebody calls back
    return 0.44, room(mix(bell(659, 0.3, 0.1, 0.8), (0.14, bell(880, 0.4, 0.14, 0.8)), (0.28, bell(659, 0.3, 0.1, 0.5))), 0.3, 0.35)


# ---------------------------------------------------------------- Warnings. Higher than the rest, so they stand out.


def warn_shield_broken():
    glass = highpass(noise(0.5, 0.12, seed=81), 1600)
    return 0.72, room(mix(scale(glass, 0.5), bell(587, 0.3, 0.09, 0.8), (0.13, bell(440, 0.3, 0.10, 0.8)), (0.26, bell(294, 0.6, 0.20)), thump(80, 0.4, 0.12)), 0.35, 0.4)


def warn_shield_back():
    return 0.50, room(mix(bell(294, 0.3, 0.09), (0.10, bell(440, 0.3, 0.10)), (0.20, bell(587, 0.5, 0.18))), 0.3, 0.35)


def warn_low_hull():
    two = mix(tone(392, 0.20, shape="triangle"), (0.22, tone(294, 0.24, shape="triangle")))
    return 0.62, room(lowpass(mix(two, (0.56, two), (1.12, scale(two, 0.8))), 2200), 0.25, 0.3)


def warn_missile():
    return 0.48, lowpass(mix(tone(740, 0.07, shape="triangle"), (0.10, tone(740, 0.07, shape="triangle"))), 2600)


def warn_torpedo():
    one = mix(tone(220, 0.20, shape="saw", level=0.6), tone(440, 0.20, shape="triangle", level=0.7))
    return 0.66, room(lowpass(mix(one, (0.27, one)), 1700), 0.25, 0.25)


def warn_aim():
    return 0.46, lowpass(wobble(swell(tone(330, 1.3, shape="triangle", bend=1.1), 0.9), 13, 0.5), 2400)


def warn_charge():
    return 0.64, lowpass(swell(drive(mix(tone(58, 1.3, shape="saw", bend=0.9), tone(87, 1.3, shape="saw", bend=0.9, level=0.6)), 1.5), 0.85), 900)


def warn_last_seconds():
    return 0.56, room(mix(tone(523, 0.14, 0.06, shape="triangle"), tone(131, 0.2, 0.07)), 0.25, 0.2)


def reloaded():
    return 0.36, room(mix(clank(0.35, 0.9, 0.018), (0.07, mix(clank(0.5, 0.7, 0.022), thump(105, 0.10, 0.03, 0.7)))), 0.2, 0.2)


def empty():
    return 0.36, mix(clank(0.6, 1.3, 0.010), crack(0.02, 0.004, 2500, 0.6, 83))


# ---------------------------------------------------------------- Utility items


def use_afterburner():
    return 0.68, room(drive(mix(thump(64, 0.4, 0.12, 1.1), rush(2.0, 200, 1500, 0.12, 91, 2.2), swell(tone(60, 2.0, bend=0.5, level=0.5), 0.15)), 1.2), 0.3, 0.4)


def use_emp_pulse():
    return 0.80, room(drive(mix(tone(900, 0.9, 0.25, 0.001, "triangle", -4.0), thump(45, 0.9, 0.3, 1.3, -0.4), scale(highpass(noise(0.5, 0.12, seed=92), 1200), 0.4)), 1.3), 0.45, 0.7)


def use_decoy():
    return 0.42, room(mix(*[(0.15 * i, bell(494 if i % 2 else 370, 0.2, 0.06, 1 - 0.2 * i)) for i in range(4)]), 0.3, 0.35)


def use_repair_kit():
    ratchet = [(0.09 * i, clank(0.4, 0.9 + 0.1 * i, 0.016)) for i in range(4)]
    return 0.50, room(mix(*ratchet, (0.38, bell(330, 0.4, 0.12, 0.8)), (0.46, bell(494, 0.5, 0.16, 0.7))), 0.3, 0.35)


def use_teleport():
    return 0.68, room(mix(swell(tone(150, 0.35, bend=2.4, level=0.8), 0.9), rush(0.4, 400, 3600, 0.8, 93, 0.9), (0.33, thump(70, 0.5, 0.15, 1.2)), (0.33, tone(1100, 0.4, 0.10, bend=-2.0, level=0.35))), 0.45, 0.6)


def use_directed_shield():
    return 0.55, room(mix(swell(tone(165, 0.5, bend=0.6), 0.4), swell(tone(247, 0.5, bend=0.6, level=0.6), 0.4), (0.3, bell(494, 0.4, 0.12, 0.4))), 0.35, 0.4)


def use_shield_wave():
    return 0.74, room(mix(thump(62, 0.6, 0.18, 1.2), swell(tone(440, 0.8, bend=-1.6, level=0.6), 0.1), rush(0.8, 300, 2400, 0.2, 94, 1.1)), 0.4, 0.5)


def use_power_wave():
    return 0.88, room(drive(mix(thump(46, 1.0, 0.32, 1.5, -0.4), swell(lowpass(tone(130, 1.1, shape="saw", bend=-1.2), 1400), 0.08), rush(1.1, 250, 2000, 0.15, 95, 1.8)), 1.5), 0.45, 0.7)


def use_shield_link():
    return 0.46, room(mix(bell(294, 0.5, 0.16), (0.06, bell(441, 0.5, 0.16, 0.8)), swell(tone(147, 0.7, level=0.5), 0.3)), 0.35, 0.45)


def use_slow_field():
    return 0.55, room(wobble(swell(mix(tone(220, 1.1, bend=-1.3), tone(331, 1.1, bend=-1.3, level=0.5)), 0.2), 7, 0.5), 0.45, 0.6)


def use_overcharge():
    return 0.64, room(drive(mix(swell(lowpass(tone(82, 0.8, shape="saw", bend=1.6), 1900), 0.85), (0.62, bell(659, 0.5, 0.14, 0.5)), (0.62, thump(80, 0.3, 0.09))), 1.3), 0.3, 0.4)


def use_fire_at_will():
    return 0.60, room(mix(*[(0.08 * i, mix(clank(0.35, 1.0 + 0.12 * i, 0.02), thump(130 + 20 * i, 0.1, 0.03, 0.7))) for i in range(4)], (0.34, bell(587, 0.4, 0.12, 0.6))), 0.3, 0.35)


def use_anchor():
    return 0.74, room(drive(mix(clank(0.7, 0.4, 0.11), thump(50, 0.8, 0.22, 1.4, -0.5), (0.05, rush(0.5, 200, 900, 0.15, 121, 1.2))), 1.3), 0.4, 0.6)


def use_smoke_screen():
    return 0.56, room(mix(thump(90, 0.25, 0.07, 0.9), (0.03, rush(1.6, 300, 1500, 0.15, 122, 2.0))), 0.3, 0.4)


def use_sentry_turret():
    return 0.56, room(mix(clank(0.5, 0.7, 0.05), (0.18, clank(0.4, 1.0, 0.03)), (0.30, tone(220, 0.35, 0.12, 0.01, "triangle", 0.8, 0.6)), (0.52, bell(523, 0.3, 0.1, 0.5))), 0.3, 0.35)


def use_supply_drone():
    return 0.50, room(mix(bell(392, 0.3, 0.09, 0.7), (0.12, bell(494, 0.4, 0.12, 0.7)), (0.05, swell(tone(140, 0.8, shape="triangle", bend=0.9, level=0.6), 0.4))), 0.3, 0.35)



def use_fast_charger():
    # Something winds up, and then it hums
    return 0.52, room(mix(swell(tone(110, 0.9, shape="triangle", bend=2.0, level=0.7), 0.8), (0.55, bell(523, 0.6, 0.18, 0.5)), (0.68, bell(784, 0.6, 0.2, 0.4))), 0.3, 0.35)


def use_countermeasures():
    # A quick row of small launches, one after the other
    launches = [(i * 0.035, scale(rush(0.45, 700, 3400 + 150 * i, 0.08, 150 + i, 1.6), 0.55)) for i in range(8)]
    return 0.56, room(mix(thump(95, 0.22, 0.06, 0.8), *launches), 0.3, 0.35)


def boss_phase():
    horn = lowpass(mix(*[tone(f, 2.4, 1.1, 0.05, "saw", level=0.45) for f in (61.7, 62.1, 92.5, 123.5)]), lambda t: 1500 * (1 - t) ** 2 + 200)
    return 0.78, room(drive(mix(horn, thump(48, 1.6, 0.5, 1.4, -0.3), (0.5, clank(0.3, 0.35, 0.16))), 1.3), 0.5, 1.0)


def gun_siege():
    return 0.90, room(drive(mix(thump(40, 1.4, 0.45, 1.7, -0.5), tone(1250, 0.5, 0.12, 0.001, "saw", -3.2, 0.5), scale(crack(0.9, 0.25, 700, 2.2, 135), 0.9), (0.05, rush(1.0, 300, 2600, 0.1, 136, 1.2))), 1.6), 0.5, 1.0)


def wormhole():
    deep = wobble(lowpass(mix(tone(38, 5.2, shape="saw", level=0.7), tone(57.5, 5.2, shape="saw", level=0.45), scale(noise(5.2, seed=131), 0.9)), lambda t: 160 + 900 * t * t), 5.5, 0.45)
    return 0.86, room(drive(mix(swell(deep, 0.62), swell(tone(110, 3.2, bend=1.6, level=0.45), 0.95), (3.0, thump(44, 1.4, 0.4, 1.6, -0.4)), (3.0, rush(1.4, 300, 2400, 0.1, 132, 1.6))), 1.4), 0.5, 0.9)


def wormhole_close():
    return 0.80, room(drive(mix(thump(60, 0.9, 0.25, 1.5, -1.0), rush(0.5, 2600, 300, 0.1, 133, 1.2), (0.05, tone(420, 0.5, 0.12, bend=-3.0, level=0.5))), 1.4), 0.45, 0.7)


def rift():
    """Quiet, because it should hardly be noticed."""
    hum = lowpass(mix(tone(62, 1.0, bend=0.7, shape="saw", level=0.6), scale(noise(1.0, seed=141), 0.35)), lambda t: 180 + 700 * t)
    return 0.30, room(swell(wobble(hum, 9, 0.35), 0.85), 0.3, 0.4)


def flare():
    return 0.74, room(drive(mix(rush(1.6, 500, 5200, 0.12, 134, 2.0), thump(70, 0.8, 0.25, 1.0, -0.3), swell(tone(660, 1.2, bend=-1.2, level=0.35), 0.08)), 1.2), 0.4, 0.6)


def warn_wormhole():
    return 0.62, room(mix(*[(0.28 * i, mix(tone(196 - 24 * i, 0.24, 0.1, shape="triangle"), tone(98 - 12 * i, 0.26, 0.12))) for i in range(3)]), 0.35, 0.5)


def warn_flare():
    return 0.56, room(mix(*[(0.22 * i, tone(440 + 110 * i, 0.2, 0.08, shape="triangle")) for i in range(3)], tone(110, 0.8, 0.3, level=0.5)), 0.3, 0.4)


def chord(notes, seconds, decay, level=1.0, attack=0.06):
    return mix(*[tone(f * d, seconds, decay, attack, "saw" if d == 1 else "triangle", level=level * 0.24) for f in notes for d in (1, 1.004, 2)])


def run_won():
    steps = ((0.0, (110, 165, 220)), (1.5, (98, 147, 196)), (3.0, (131, 196, 262)), (4.5, (147, 220, 294, 370)))
    parts = [(at, lowpass(chord(notes, 6.0 if at > 4 else 2.6, 2.6 if at > 4 else 1.0), 1500)) for at, notes in steps]
    return 0.80, room(drive(mix(*parts, *[(at, thump(55, 1.0, 0.3, 0.9)) for at, _ in steps], (4.5, bell(587, 4.0, 1.4, 0.35)), (4.9, bell(880, 3.6, 1.3, 0.25))), 1.2), 0.5, 1.2)


def run_lost():
    steps = ((0.0, (110, 131, 165)), (1.9, (98, 117, 147)), (3.8, (73, 110, 131)))
    parts = [(at, lowpass(chord(notes, 6.5 if at > 3 else 3.0, 2.4 if at > 3 else 1.2), 850)) for at, notes in steps]
    return 0.70, room(mix(*parts, *[(at, thump(46, 1.4, 0.45, 0.8, -0.3)) for at, _ in steps]), 0.5, 1.2)


MUSIC = (run_won, run_lost)

FIGHT = tuple(value for name, value in list(globals().items())
              if callable(value) and name.startswith(("gun_", "beam_", "enemy_", "hit_", "hurt_", "explosion_", "warn_", "use_", "caretaker_"))
              or name in ("boss_phase", "wormhole", "wormhole_close", "rift", "flare", "engine_loop", "mine_drop", "bump", "jump", "jump_warning", "collect", "reloaded", "empty",
                          "zap", "hiss", "door_shut", "found"))

# ---------------------------------------------------------------- Writing


def save(folder, make):
    peak, samples = make()
    loudest = max(abs(v) for v in samples)
    samples = [v / loudest * peak for v in samples]

    os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    path = os.path.join(OUT, folder, make.__name__ + ".wav")
    with wave.open(path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(b"".join(struct.pack("<h", round(v * 32767)) for v in samples))

    # The loudest 50 ms say more about how loud it sounds than one sample
    step = length(0.05)
    rms = max(
        math.sqrt(sum(v * v for v in samples[i:i + step]) / step)
        for i in range(0, max(len(samples) - step, 1), step // 2)
    )
    print(f"{make.__name__:12} {len(samples) / RATE:5.2f} s  peak {peak:.2f}  "
          f"loudest part {20 * math.log10(rms):6.1f} dB  starts {samples[0]:.3f}  ends {samples[-1]:.4f}")


def run(job):
    save(*job)


if __name__ == "__main__":
    wanted = sys.argv[1:]
    jobs = [("ui", sound) for sound in UI] + [("fight", sound) for sound in FIGHT] + [("music", sound) for sound in MUSIC]
    jobs = [job for job in jobs if not wanted or job[1].__name__ in wanted]

    with multiprocessing.Pool() as pool:
        pool.map(run, jobs, chunksize=1)

    print(f"{len(jobs)} sounds")
