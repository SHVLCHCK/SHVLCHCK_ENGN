"""Makes the shelf's wood pictures. Own work, from noise. Every picture that runs across joins itself left to right."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

S = 2  # drawn twice as large, then made smaller, so that grain lines stay smooth

def noise(rng, h, w, sx, sy):
    """Smooth noise that repeats in both directions. sx and sy are how long a blob is, in pixels. Spread is 1."""
    f = np.fft.fft2(rng.standard_normal((h, w)))
    ky = np.fft.fftfreq(h)[:, None]; kx = np.fft.fftfreq(w)[None, :]
    f *= np.exp(-2 * np.pi**2 * ((kx * sx)**2 + (ky * sy)**2)); f[0, 0] = 0
    n = np.real(np.fft.ifft2(f)); return n / (n.std() + 1e-9)

def ramp(t, stops):
    xs = [s[0] for s in stops]
    return np.stack([np.interp(t, xs, [s[1][i] for s in stops]) for i in range(3)], -1)

def board(seed, w, h, tone=1.0, knots=2, spacing=9.0, hue=(0, 0, 0)):
    """A board lying flat, grain from left to right."""
    rng = np.random.default_rng(seed); W, H = w * S, h * S
    y, x = np.mgrid[0:H, 0:W].astype(float)
    flow = noise(rng, H, W, 130*S, 30*S) * 7*S + noise(rng, H, W, 45*S, 10*S) * 1.6*S
    v = y + flow
    places = []
    for k in range(knots):
        kx = (k + rng.uniform(-.1, 1.1)) / knots * W % W; ky = rng.uniform(.3, .7) * H
        r = rng.uniform(3.5, 6.5) * S * min(1.0, h / 34)
        dx = (x - kx + W/2) % W - W/2; dy = y - ky
        d = np.hypot(dx / 2.1, dy)
        v += -np.sign(dy) * r * 1.9 * np.exp(-(dx / (r*6))**2) * np.exp(-(np.maximum(np.abs(dy)-r, 0) / (r*2.2))**2)  # grain bends around it
        places.append((d, dx, dy, r))
    # growth rings: widths differ, each ends in a sharp dark line
    steps = np.cumsum(rng.uniform(.45, 1.7, 400)) * spacing * S
    base = v + 100*spacing*S
    i = np.clip(np.searchsorted(steps, base) - 1, 0, 397)
    p = (base - steps[i]) / (steps[i+1] - steps[i])
    strength = rng.uniform(.45, 1.0, 400)[i]
    late = np.where(p < .82, (p/.82)**3, 1 - ((p-.82)/.18)) * strength
    t = .70 - .48*late + noise(rng, H, W, 90*S, 7*S)*.055 + noise(rng, H, W, 14*S, .7*S)*.05 + noise(rng, H, W, 250*S, 60*S)*.06
    pores = noise(rng, H, W, 3.5*S, .45*S)
    t -= np.clip(pores - 1.6, 0, 1) * (.10 + .12*late)
    for d, dx, dy, r in places:
        core = np.clip((r*1.25 - d) / (r*.5), 0, 1)
        rings = .5 + .5*np.sin(d / (1.1*S) * 2.0 + noise(rng, H, W, 4*S, 4*S))
        t = t*(1-core) + (.13 + .16*rings*np.clip(d/r, 0, 1))*core
        t -= .16*np.exp(-((d - r*1.3)/(r*.28))**2)
    c = ramp(np.clip(t, 0, 1), [(0, (34, 17, 8)), (.22, (72, 38, 17)), (.45, (124, 74, 36)), (.68, (164, 106, 56)), (1, (198, 143, 86))])
    c = c * tone + np.array(hue)
    return Image.fromarray(np.clip(c, 0, 255).astype(np.uint8), 'RGB').resize((w, h), Image.LANCZOS)

def shade(im, top, bottom, gamma=1.0):
    """Light from above: multiplies by top at the upper edge down to bottom at the lower one."""
    a = np.asarray(im).astype(float); k = top + (bottom-top) * np.linspace(0, 1, im.height)**gamma
    return Image.fromarray(np.clip(a * k[:, None, None], 0, 255).astype(np.uint8), 'RGB')

def line(im, y, colour, alpha, h=1):
    l = Image.new('RGBA', im.size); ImageDraw.Draw(l).rectangle([0, y, im.width, y+h-1], fill=colour + (alpha,))
    return Image.alpha_composite(im.convert('RGBA'), l).convert('RGB')

def shelf_board(seed, w=1024):
    """Top seen a little from above, a rounded front lip and the front edge, 56 high."""
    out = Image.new('RGB', (w, 56))
    out.paste(shade(board(seed, w, 14, tone=1.16, knots=2, spacing=4), .78, 1.08), (0, 0))
    front = shade(board(seed+1, w, 42, tone=1.0, knots=3, spacing=8), 1.14, .70, 1.3)
    out.paste(front, (0, 14))
    out = line(out, 13, (255, 226, 180), 120); out = line(out, 14, (255, 236, 200), 170); out = line(out, 15, (255, 220, 170), 80)
    out = line(out, 54, (30, 14, 6), 110, 2)
    return out

def back_wall(seed, w=1040, h=632):
    """Upright planks of uneven width and color."""
    rng = np.random.default_rng(seed); out = Image.new('RGB', (w, h)); x = 0; n = 0
    widths = [112, 96, 138, 104, 124, 90, 130, 118, 128]
    for pw in widths:
        if x >= w: break
        pw = min(pw, w - x)
        p = board(seed + 10 + n, h, pw, tone=rng.uniform(.34, .50), knots=int(rng.integers(0, 3)), spacing=rng.uniform(8, 15),
                  hue=(rng.uniform(-2, 5), 0, rng.uniform(-2, 2))).rotate(90, expand=True)
        out.paste(p, (x, 0))
        d = ImageDraw.Draw(out)
        d.rectangle([x, 0, x+1, h], fill=(10, 6, 3)); d.line([(x+2, 0), (x+2, h)], fill=(84, 55, 32))
        x += pw; n += 1
    return out

def upright(seed, h=644, w=26):
    a = np.asarray(board(seed, h, w, tone=.92, knots=1, spacing=5).rotate(90, expand=True)).astype(float)
    k = np.interp(np.arange(w), [0, 2, 6, w-6, w-1], [.65, 1.25, 1.0, .9, .55])
    return Image.fromarray(np.clip(a*k[None, :, None], 0, 255).astype(np.uint8), 'RGB')

def end_grain(seed, w=26, h=42):
    """The cut end of a board: rings around a heart that lies outside of it."""
    rng = np.random.default_rng(seed); W, H = w*4, h*4
    y, x = np.mgrid[0:H, 0:W].astype(float)
    d = np.hypot(x - W*rng.uniform(.0, 1.0), y - H*1.25) + noise(rng, H, W, 14, 14)*3
    p = (d / 17.0) % 1
    t = .55 - .38*np.clip((p-.55)/.35, 0, 1) + noise(rng, H, W, 1.6, 1.6)*.09
    t -= np.clip(noise(rng, H, W, 30, 1.5) - 2.0, 0, 1)*.25  # fine checks
    c = ramp(np.clip(t, 0, 1), [(0, (30, 15, 7)), (.3, (70, 37, 16)), (.6, (128, 80, 42)), (1, (178, 126, 76))])
    im = Image.fromarray(c.astype(np.uint8), 'RGB').resize((w, h), Image.LANCZOS)
    d2 = ImageDraw.Draw(im); d2.rectangle([0, 0, w-1, h-1], outline=(38, 19, 8)); d2.line([(1, 1), (w-2, 1)], fill=(214, 164, 108))
    return im

def shadow(w, h, blur, alpha, pad):
    im = Image.new('RGBA', (w+2*pad, h+2*pad)); ImageDraw.Draw(im).rounded_rectangle([pad, pad, pad+w, pad+h], 8, fill=(0, 0, 0, alpha))
    return im.filter(ImageFilter.GaussianBlur(blur))

def make(folder):
    os.makedirs(folder, exist_ok=True)
    pictures = {
        'wall': back_wall(100), 'board-1': shelf_board(21), 'board-2': shelf_board(57),
        'rail': shade(board(83, 1024, 20, tone=.96, knots=2, spacing=6), 1.2, .68),
        'upright-left': upright(5), 'upright-right': upright(9), 'end-1': end_grain(3), 'end-2': end_grain(4),
        'end-3': end_grain(11, 26, 20), 'end-4': end_grain(12, 26, 20),
        'cartridge-shadow': shadow(178, 214, 10, 235, 30), 'foot-shadow': shadow(172, 5, 3, 210, 12),
    }
    for name, im in pictures.items():
        im.save(os.path.join(folder, name + '.png'))

if __name__ == '__main__':
    make(sys.argv[1])
