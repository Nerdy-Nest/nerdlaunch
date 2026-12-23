"""Draw site/share.jpg, the 1200x630 picture shown when the website is shared.

Usage (from the repository folder):
    python scripts/site-share.py "N:\\path\\to\\Live Tools\\tools"
    python scripts/site-share.py "N:\\path\\to\\Live Tools\\tools" --out other.jpg

Needs Pillow:  pip install pillow
The look is the one Nerdy Nest's other tools use (Custom Drive's tools/custom-drive-share.py): paper
background, blue glow, condensed headline. The fonts and the logo are not kept in this repository.
They are read from that tools folder: fonts/ (Barlow, Barlow Condensed, JetBrains Mono) and
brand/logo-lockup.png. The picture on the right is docs/screenshots/keys.png.
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCREENSHOT = os.path.join(ROOT, 'docs', 'screenshots', 'keys.png')
OUT = os.path.join(ROOT, 'site', 'share.jpg')

W, H = 1200, 630
M = 64       # outer margin
SPLIT = 590  # text on the left of this line, the screenshot on the right
PAPER = (0xF3, 0xF6, 0xFB)
NAVY = (0x1A, 0x27, 0x44)
BLUE = (0x2D, 0x63, 0xAD)
SKY = (0x5B, 0x97, 0xEB)
LEDE = (0x3A, 0x4A, 0x6B)
FOOT = (0x5C, 0x6E, 0x90)
BOX_LINE = (0xDB, 0xE4, 0xF2)

EYEBROW = 'NERDLAUNCH'
TAG = 'FREE WINDOWS APP'
LINE1 = 'PRESS A KEY.'
LINE2 = 'OPEN ANYTHING.'
TEXT = 'Turn any keyboard or macropad into a launcher for your apps, files and websites.'
HOST = 'nerdlaunch.nerdy-nest.com'


def main(argv):
    if not argv:
        sys.exit(__doc__)
    tools = argv[0]
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else OUT

    def font(size, kind='body'):
        file = {'display': 'BarlowCondensed-ExtraBold.ttf', 'body': 'Barlow-Regular.ttf',
                'mono': 'JetBrainsMono.ttf', 'mono-bold': 'JetBrainsMono.ttf'}[kind]
        path = os.path.join(tools, 'fonts', file)
        if not os.path.exists(path):
            sys.exit('font missing: ' + path)
        f = ImageFont.truetype(path, size)
        if kind.startswith('mono'):
            f.set_variation_by_axes([700 if kind == 'mono-bold' else 500])
        return f

    def spaced(xy, text, fnt, fill, em, anchor_right=False):
        """Text with letter spacing given in em."""
        gap = fnt.size * em
        x, y = xy
        if anchor_right:
            x -= sum(d.textlength(c, font=fnt) for c in text) + gap * (len(text) - 1)
        for c in text:
            d.text((x, y), c, font=fnt, fill=fill)
            x += d.textlength(c, font=fnt) + gap

    # Paper background with a soft blue glow behind the screenshot.
    cx, cy = (SPLIT + W - 30) / 2, H / 2 + 6
    canvas = Image.new('RGB', (W, H), PAPER)
    r = 520
    glow = Image.new('L', (W, H), 0)
    ImageDraw.Draw(glow).ellipse([cx + 60 - r * 0.55, cy - r * 0.55, cx + 60 + r * 0.55, cy + r * 0.55], fill=round(255 * 0.42))
    canvas.paste(Image.new('RGB', (W, H), SKY), (0, 0), glow.filter(ImageFilter.GaussianBlur(r * 0.3)))
    d = ImageDraw.Draw(canvas)

    # Top: the Nerdy Nest logo on the left, the tag on the right.
    lockup = os.path.join(tools, 'brand', 'logo-lockup.png')
    if not os.path.exists(lockup):
        sys.exit('logo missing: ' + lockup)
    logo = Image.open(lockup).convert('RGBA')
    logo = logo.crop(logo.getbbox())
    logo = logo.resize((round(logo.width * 70 / logo.height), 70), Image.LANCZOS)
    canvas.paste(logo, (M, 36), logo)
    spaced((W - M, 62), TAG, font(17, 'mono-bold'), BLUE, 0.08, anchor_right=True)

    # Left: eyebrow, two-line headline (made smaller until it fits), text, address.
    col = SPLIT - M - 30
    size = 104
    while size > 56 and max(d.textlength(t, font=font(size, 'display')) for t in (LINE1, LINE2)) > col:
        size -= 2
    body = font(26)
    lines, cur = [], ''
    for word in TEXT.split():
        t = (cur + ' ' + word).strip()
        if d.textlength(t, font=body) <= col or not cur:
            cur = t
        else:
            lines.append(cur)
            cur = word
    lines.append(cur)
    step = round(size * 0.9)
    height = 18 + 22 + step * 2 + 22 + 36 * len(lines)
    y = 150 + max(0, (370 - height) // 2)
    spaced((M, y), EYEBROW, font(18, 'mono-bold'), BLUE, 0.12)
    y += 18 + 22
    d.text((M - 2, y + round(size * 0.72)), LINE1, font=font(size, 'display'), fill=NAVY, anchor='ls')
    d.text((M - 2, y + step + round(size * 0.72)), LINE2, font=font(size, 'display'), fill=BLUE, anchor='ls')
    y += step * 2 + 22
    for line in lines:
        d.text((M, y), line, font=body, fill=LEDE)
        y += 36
    d.text((M, H - 72), HOST, font=font(18, 'mono'), fill=FOOT)

    # Right: the app's window with rounded corners, a thin outline and a soft shadow.
    shot = Image.open(SCREENSHOT).convert('RGB')
    scale = min((W - 44 - SPLIT) / shot.width, 400 / shot.height)
    shot = shot.resize((round(shot.width * scale), round(shot.height * scale)), Image.LANCZOS)
    x, y = round(cx - shot.width / 2), round(cy - shot.height / 2)
    box = [x, y, x + shot.width - 1, y + shot.height - 1]
    shadow = Image.new('L', (W, H), 0)
    ImageDraw.Draw(shadow).rounded_rectangle([box[0], box[1] + 22, box[2], box[3] + 22], radius=12, fill=round(255 * 0.30))
    canvas.paste(Image.new('RGB', (W, H), NAVY), (0, 0), shadow.filter(ImageFilter.GaussianBlur(24)))
    mask = Image.new('L', shot.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, shot.width - 1, shot.height - 1], radius=12, fill=255)
    canvas.paste(shot, (x, y), mask)
    ImageDraw.Draw(canvas).rounded_rectangle(box, radius=12, outline=BOX_LINE, width=2)

    canvas.save(out, 'JPEG', quality=90, optimize=True, subsampling=0)
    print('wrote', out, os.path.getsize(out) // 1024, 'KB')


if __name__ == '__main__':
    main(sys.argv[1:])
