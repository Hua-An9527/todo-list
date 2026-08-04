from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "src" / "TodoList.App" / "Assets"

INDIGO = "#5B5CE2"
WHITE = "#FFFFFF"
GREEN = "#35D39A"
MASTER_SIZE = 1024
ICO_SIZES = (16, 20, 24, 32, 40, 48, 64, 128, 256)


def rounded_polyline(draw: ImageDraw.ImageDraw, points: list[tuple[int, int]], color: str, width: int) -> None:
    draw.line(points, fill=color, width=width, joint="curve")
    radius = width // 2
    for x, y in points:
        draw.ellipse((x - radius, y - radius, x + radius, y + radius), fill=color)


def render_master() -> Image.Image:
    image = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((64, 64, 960, 960), radius=200, fill=INDIGO)
    draw.rounded_rectangle((454, 320, 570, 790), radius=30, fill=WHITE)
    draw.rounded_rectangle((270, 250, 754, 370), radius=30, fill=WHITE)
    rounded_polyline(draw, [(610, 660), (702, 752), (854, 570)], GREEN, 72)
    return image


def render_mark(size: int) -> Image.Image:
    if size <= 0:
        raise ValueError("Icon size must be positive.")
    return render_master().resize((size, size), Image.Resampling.LANCZOS)


def place_centered(canvas_size: tuple[int, int], mark_size: int) -> Image.Image:
    canvas = Image.new("RGBA", canvas_size, (0, 0, 0, 0))
    mark = render_mark(mark_size)
    left = (canvas_size[0] - mark_size) // 2
    top = (canvas_size[1] - mark_size) // 2
    canvas.alpha_composite(mark, (left, top))
    return canvas


def save_png(name: str, image: Image.Image) -> None:
    image.save(ASSETS / name, format="PNG", optimize=True)


def main() -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)

    square_assets = {
        "LockScreenLogo.scale-200.png": 48,
        "Square150x150Logo.scale-200.png": 300,
        "Square44x44Logo.scale-200.png": 88,
        "Square44x44Logo.targetsize-24_altform-unplated.png": 24,
        "Square44x44Logo.targetsize-48_altform-lightunplated.png": 48,
        "StoreLogo.png": 50,
    }
    for name, size in square_assets.items():
        save_png(name, render_mark(size))

    save_png("Wide310x150Logo.scale-200.png", place_centered((620, 300), 240))
    save_png("SplashScreen.scale-200.png", place_centered((1240, 600), 360))

    icon = render_mark(256)
    icon.save(ASSETS / "AppIcon.ico", format="ICO", sizes=[(size, size) for size in ICO_SIZES])


if __name__ == "__main__":
    main()

