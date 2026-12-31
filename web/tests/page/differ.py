"""differ.py: where the pictures shots/differ-*.js.png and .cs.png part, and that place of both, side by side."""
import glob, os
from PIL import Image, ImageChops
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../work/page/shots"))
for name in sorted(glob.glob("differ-*.js.png")):
    a, b = [Image.open(name.replace(".js.", "." + side + ".")).convert("RGB") for side in ("js", "cs")]
    off = ImageChops.difference(a, b)
    box = off.getbbox()
    print(name, box, off.getextrema())
    if not box:
        continue
    x0, y0, x1, y1 = max(0, box[0] - 50), max(0, box[1] - 40), min(a.width, box[2] + 50), min(a.height, box[3] + 40)
    both = Image.new("RGB", ((x1 - x0) * 2 + 10, y1 - y0))
    both.paste(a.crop((x0, y0, x1, y1)), (0, 0))
    both.paste(b.crop((x0, y0, x1, y1)), (x1 - x0 + 10, 0))
    both.save("crop-" + name)
