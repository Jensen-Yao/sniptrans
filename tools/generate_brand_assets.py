from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont


ROOT = Path(__file__).resolve().parents[1]
APP_ASSETS = ROOT / "src" / "SnipTrans.App" / "Assets"
DOC_ASSETS = ROOT / "docs" / "assets"


def draw_mark(size: int) -> Image.Image:
    scale = size / 1024
    image = Image.new("RGBA", (size, size), (0, 0, 0, 0))

    shadow = Image.new("RGBA", image.size, (0, 0, 0, 0))
    shadow_draw = ImageDraw.Draw(shadow)
    margin = round(82 * scale)
    radius = round(218 * scale)
    shadow_draw.rounded_rectangle(
        (margin, margin + round(22 * scale), size - margin, size - margin + round(22 * scale)),
        radius=radius,
        fill=(0, 0, 0, 72),
    )
    shadow = shadow.filter(ImageFilter.GaussianBlur(max(1, round(34 * scale))))
    image.alpha_composite(shadow)

    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle(
        (margin, margin, size - margin, size - margin),
        radius=radius,
        fill="#007AFF",
    )

    white = "#FFFFFF"
    stroke = max(2, round(54 * scale))
    corner = round(170 * scale)
    inset = round(242 * scale)

    draw.line((inset, inset + corner, inset, inset, inset + corner, inset), fill=white, width=stroke, joint="curve")
    draw.line(
        (size - inset - corner, size - inset, size - inset, size - inset, size - inset, size - inset - corner),
        fill=white,
        width=stroke,
        joint="curve",
    )

    line_width = max(2, round(46 * scale))
    y1 = round(420 * scale)
    y2 = round(578 * scale)
    draw.line((round(310 * scale), y1, round(690 * scale), y1), fill=white, width=line_width)
    draw.polygon(
        [
            (round(690 * scale), round(354 * scale)),
            (round(786 * scale), y1),
            (round(690 * scale), round(486 * scale)),
        ],
        fill=white,
    )
    draw.line((round(714 * scale), y2, round(334 * scale), y2), fill=white, width=line_width)
    draw.polygon(
        [
            (round(334 * scale), round(512 * scale)),
            (round(238 * scale), y2),
            (round(334 * scale), round(644 * scale)),
        ],
        fill=white,
    )
    return image


def load_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    font_name = "seguisb.ttf" if bold else "segoeui.ttf"
    font_path = Path("C:/Windows/Fonts") / font_name
    if font_path.exists():
        return ImageFont.truetype(str(font_path), size)
    return ImageFont.load_default()


def draw_demo_source() -> Image.Image:
    image = Image.new("RGB", (1280, 720), "#F5F5F7")
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((72, 62, 1208, 658), radius=32, fill="#FFFFFF", outline="#D9D9DE", width=2)
    draw.rounded_rectangle((112, 106, 184, 178), radius=18, fill="#007AFF")
    draw.text((134, 117), "S", font=load_font(36, bold=True), fill="#FFFFFF")
    draw.text((214, 112), "SnipTrans Notes", font=load_font(34, bold=True), fill="#1D1D1F")
    draw.text((112, 248), "The best tools disappear into your workflow.", font=load_font(46, bold=True), fill="#1D1D1F")
    draw.text((112, 330), "Capture one region. OCR runs locally.", font=load_font(30), fill="#48484A")
    draw.text((112, 378), "Translation arrives in seconds.", font=load_font(30), fill="#48484A")
    draw.rounded_rectangle((112, 500, 388, 562), radius=16, fill="#E8F2FF")
    draw.text((145, 514), "CAPTURE", font=load_font(22, bold=True), fill="#0066D6")
    draw.rounded_rectangle((412, 500, 638, 562), radius=16, fill="#EAF7EE")
    draw.text((478, 514), "READ", font=load_font(22, bold=True), fill="#248A3D")
    draw.rounded_rectangle((662, 500, 978, 562), radius=16, fill="#FFF4E5")
    draw.text((718, 514), "TRANSLATE", font=load_font(22, bold=True), fill="#A15C00")
    return image


def main() -> None:
    APP_ASSETS.mkdir(parents=True, exist_ok=True)
    DOC_ASSETS.mkdir(parents=True, exist_ok=True)

    source = draw_mark(1024)
    source.save(APP_ASSETS / "SnipTrans.png", optimize=True)
    source.resize((512, 512), Image.Resampling.LANCZOS).save(DOC_ASSETS / "logo.png", optimize=True)

    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    frames = [source.resize((size, size), Image.Resampling.LANCZOS) for size in sizes]
    frames[-1].save(
        APP_ASSETS / "SnipTrans.ico",
        format="ICO",
        sizes=[(size, size) for size in sizes],
        append_images=frames[:-1],
    )
    draw_demo_source().save(DOC_ASSETS / "demo-source.png", optimize=True)


if __name__ == "__main__":
    main()
