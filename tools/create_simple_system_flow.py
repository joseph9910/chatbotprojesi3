from pathlib import Path
from textwrap import wrap

from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
DOCS.mkdir(exist_ok=True)

PNG_PATH = DOCS / "bt-destek-chatbot-sistem-akis-semasi-sekilli.png"
DOCX_PATH = DOCS / "bt-destek-chatbot-sistem-akis-semasi-sekilli.docx"


def load_font(name: str, size: int):
    for candidate in [
        Path("C:/Windows/Fonts") / name,
        Path("C:/Windows/Fonts/segoeui.ttf"),
        Path("C:/Windows/Fonts/arial.ttf"),
    ]:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


TITLE = load_font("segoeuib.ttf", 42)
SUB = load_font("segoeui.ttf", 21)
BOX_TITLE = load_font("segoeuib.ttf", 19)
BOX_TEXT = load_font("segoeui.ttf", 16)
SMALL = load_font("segoeuib.ttf", 15)


def arrow(draw, start, end, color="#8A97A8", width=4):
    draw.line((start, end), fill=color, width=width)
    sx, sy = start
    ex, ey = end
    if abs(ex - sx) >= abs(ey - sy):
        sign = 1 if ex > sx else -1
        head = [(ex, ey), (ex - sign * 16, ey - 9), (ex - sign * 16, ey + 9)]
    else:
        sign = 1 if ey > sy else -1
        head = [(ex, ey), (ex - 9, ey - sign * 16), (ex + 9, ey - sign * 16)]
    draw.polygon(head, fill=color)


def elbow(draw, points, color="#8A97A8", width=4):
    draw.line(points, fill=color, width=width, joint="curve")
    arrow(draw, points[-2], points[-1], color=color, width=0)


def box(draw, xy, title, text, fill="#FFFFFF", outline="#D7DEE8", accent="#2563EB", radius=24):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=2)
    draw.rounded_rectangle((x1, y1, x1 + 10, y2), radius=12, fill=accent)
    tx, ty = x1 + 24, y1 + 18
    draw.text((tx, ty), title, font=BOX_TITLE, fill="#111827")
    y = ty + 32
    wrap_width = max(18, int((x2 - x1 - 48) / 8.5))
    for line in wrap(text, width=wrap_width):
        draw.text((tx, y), line, font=BOX_TEXT, fill="#526071")
        y += 22


def terminator(draw, xy, title, text, fill="#F5F3FF", outline="#C4B5FD"):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=(y2 - y1) // 2, fill=fill, outline=outline, width=2)
    bbox = draw.textbbox((0, 0), title, font=BOX_TITLE)
    draw.text((x1 + (x2 - x1 - (bbox[2] - bbox[0])) / 2, y1 + 18), title, font=BOX_TITLE, fill="#111827")
    if text:
        bbox2 = draw.textbbox((0, 0), text, font=BOX_TEXT)
        draw.text((x1 + (x2 - x1 - (bbox2[2] - bbox2[0])) / 2, y1 + 50), text, font=BOX_TEXT, fill="#526071")


def process(draw, xy, title, text, fill="#FFFFFF", outline="#D7DEE8", accent="#2563EB"):
    box(draw, xy, title, text, fill, outline, accent, radius=4)


def document(draw, xy, title, text, fill="#FEE2E2", outline="#FCA5A5", accent="#DC2626"):
    x1, y1, x2, y2 = xy
    draw.rectangle((x1, y1, x2, y2 - 18), fill=fill, outline=outline, width=2)
    draw.arc((x1, y2 - 36, x2, y2), start=0, end=180, fill=outline, width=2)
    draw.line((x1, y2 - 18, x1, y1), fill=outline, width=2)
    draw.line((x2, y2 - 18, x2, y1), fill=outline, width=2)
    draw.rounded_rectangle((x1, y1, x1 + 10, y2 - 18), radius=3, fill=accent)
    tx, ty = x1 + 24, y1 + 16
    draw.text((tx, ty), title, font=BOX_TITLE, fill="#111827")
    y = ty + 32
    for line in wrap(text, width=max(18, int((x2 - x1 - 48) / 8.5))):
        draw.text((tx, y), line, font=BOX_TEXT, fill="#526071")
        y += 22


def diamond(draw, center, size, title, text, fill="#FFFBEB", outline="#FDE68A", accent="#D97706"):
    cx, cy = center
    w, h = size
    pts = [(cx, cy - h // 2), (cx + w // 2, cy), (cx, cy + h // 2), (cx - w // 2, cy)]
    draw.polygon(pts, fill=fill, outline=outline)
    draw.line((cx - w // 2 + 14, cy, cx - w // 2 + 34, cy - 18), fill=accent, width=5)
    bbox = draw.textbbox((0, 0), title, font=BOX_TITLE)
    draw.text((cx - (bbox[2] - bbox[0]) / 2, cy - 25), title, font=BOX_TITLE, fill="#111827")
    bbox2 = draw.textbbox((0, 0), text, font=BOX_TEXT)
    draw.text((cx - (bbox2[2] - bbox2[0]) / 2, cy + 5), text, font=BOX_TEXT, fill="#526071")


def label(draw, xy, text, fill="#FFFFFF", color="#667085"):
    x, y = xy
    bbox = draw.textbbox((0, 0), text, font=SMALL)
    draw.rounded_rectangle((x, y, x + bbox[2] - bbox[0] + 24, y + 28), radius=14, fill=fill, outline="#E6EAF0")
    draw.text((x + 12, y + 6), text, font=SMALL, fill=color)


def create_png():
    img = Image.new("RGB", (1700, 1540), "#F7F9FC")
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((40, 40, 1660, 1500), radius=42, fill="#FFFFFF", outline="#E6EAF0", width=2)
    draw.text((90, 78), "BT Destek Chatbot Sistem Akis Semasi", font=TITLE, fill="#111827")
    draw.text((92, 138), "Kullanici kategori secebilir veya sorununu yazabilir; sistem once cozum dener, gerekirse ticket olusturur.", font=SUB, fill="#667085")

    terminator(draw, (640, 205, 1060, 285), "Baslangic", "Kullanici chatbot ekranini acar.", "#F5F3FF", "#DDD6FE")
    process(draw, (640, 340, 1060, 430), "Chatbot iki yol sunar", "Kategori secimi veya sorun yazma.", "#F8FAFC", "#D7DEE8", "#7C3AED")
    arrow(draw, (850, 285), (850, 340))

    diamond(draw, (850, 535), (340, 160), "Kullanici secimi", "Kategori / Serbest metin", "#FFFBEB", "#FDE68A", "#D97706")
    arrow(draw, (850, 430), (850, 455))

    process(draw, (170, 635, 560, 750), "Hazir kategori secimi", "Ilgili alana gore tani sorulari sorulur.", "#EFF6FF", "#BFDBFE", "#2563EB")
    process(draw, (1140, 635, 1530, 750), "Sorununu yazar", "Sistem once klasik sorunlari arar.", "#F5F3FF", "#DDD6FE", "#7C3AED")
    elbow(draw, [(680, 535), (365, 535), (365, 635)])
    elbow(draw, [(1020, 535), (1335, 535), (1335, 635)])
    label(draw, (440, 500), "Kategori")
    label(draw, (1160, 500), "Serbest metin")

    diamond(draw, (850, 835), (390, 170), "Klasik sorun bulundu mu?", "veya kategori akisi tamamlandi mi?", "#ECFDF5", "#BBF7D0", "#16A34A")
    elbow(draw, [(365, 750), (365, 835), (655, 835)])
    elbow(draw, [(1335, 750), (1335, 835), (1045, 835)])

    process(draw, (595, 975, 1105, 1095), "Cozum adimi verilir", "Klasik sorunlarda hemen cozum verilir. Karmasik veya tanimsiz sorunlarda AI modu aktifse sade oneri uretilir.", "#ECFDF5", "#BBF7D0", "#16A34A")
    arrow(draw, (850, 920), (850, 975))

    diamond(draw, (850, 1210), (360, 160), "Cozum ise yaradi mi?", "Evet / Hayir", "#F8FAFC", "#D7DEE8", "#475467")
    arrow(draw, (850, 1095), (850, 1130))

    terminator(draw, (170, 1170, 520, 1250), "Cozuldu", "Konusma kapanir.", "#ECFDF5", "#BBF7D0")
    process(draw, (1180, 1135, 1530, 1245), "Alternatif adimlar", "Sorun devam ederse hemen ticket acilmaz; yeni adimlar denenir.", "#FEFCE8", "#FDE68A", "#CA8A04")
    document(draw, (1180, 1290, 1530, 1440), "Ticket ve admin", "Birden fazla denemeden sonra ticket olusturulur; admin panelinde durum guncellenir.", "#FEE2E2", "#FCA5A5", "#DC2626")
    elbow(draw, [(670, 1210), (520, 1210)])
    elbow(draw, [(1030, 1210), (1180, 1190)])
    arrow(draw, (1355, 1245), (1355, 1290))
    label(draw, (545, 1178), "Evet")
    label(draw, (1080, 1160), "Hayir")

    draw.rounded_rectangle((90, 1450, 1045, 1485), radius=16, fill="#F8FAFC", outline="#E6EAF0", width=2)
    draw.text((118, 1458), "Ozet:", font=SMALL, fill="#111827")
    draw.text((168, 1458), "Sistem once cozum dener; cozulmeyen sorunlari ticket olarak admin paneline aktarir.", font=BOX_TEXT, fill="#526071")
    img.save(PNG_PATH, quality=95)


def create_docx():
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Cm(1.5)
    section.bottom_margin = Cm(1.5)
    section.left_margin = Cm(1.6)
    section.right_margin = Cm(1.6)

    styles = doc.styles
    styles["Normal"].font.name = "Arial"
    styles["Normal"].font.size = Pt(10.5)
    styles["Title"].font.name = "Arial"
    styles["Title"].font.size = Pt(21)
    styles["Title"].font.bold = True
    styles["Heading 1"].font.name = "Arial"
    styles["Heading 1"].font.size = Pt(14)
    styles["Heading 1"].font.bold = True

    title = doc.add_paragraph(style="Title")
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.add_run("BT Destek Chatbot Sistem Akis Semasi")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = subtitle.add_run("Kullanici kategori secebilir veya sorununu yazabilir; sistem once cozum dener, gerekirse ticket olusturur.")
    run.font.name = "Arial"
    run.font.size = Pt(10.5)
    run.font.color.rgb = RGBColor(102, 112, 133)

    doc.add_picture(str(PNG_PATH), width=Inches(6.8))
    doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("Kisa Aciklama", level=1)
    items = [
        "Kullanici chatbot ekranini acar.",
        "Chatbot kullaniciya iki yol sunar: kategori secmek veya sorunu yazmak.",
        "Kategori secilirse ilgili alana gore tani sorulari sorulur.",
        "Serbest metin yazilirsa sistem once klasik sorunlari arar.",
        "Klasik sorun bulunursa chatbot hemen cozum adimi verir.",
        "Karmasik veya tanimsiz sorunlarda AI modu aktifse sade oneriler uretilir.",
        "Kullanici cozum sonucunu belirtir.",
        "Sorun devam ederse alternatif adimlar denenir.",
        "Birden fazla denemeden sonra cozulmezse destek talebi olusturulur.",
        "Ticket admin panelinde gorulur ve BT yetkilisi tarafindan guncellenir.",
    ]
    for item in items:
        doc.add_paragraph(item, style="List Bullet")

    doc.save(DOCX_PATH)


if __name__ == "__main__":
    create_png()
    create_docx()
    print(DOCX_PATH)
    print(PNG_PATH)
