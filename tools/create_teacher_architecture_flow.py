from pathlib import Path
from textwrap import wrap

from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
DOCS.mkdir(exist_ok=True)

PNG_PATH = DOCS / "bolum-6-bt-destek-chatbot-sistem-mimarisi.png"
DOCX_PATH = DOCS / "bolum-6-bt-destek-chatbot-sistem-mimarisi.docx"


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
BOX_TITLE = load_font("segoeuib.ttf", 18)
BOX_TEXT = load_font("segoeui.ttf", 15)
SMALL = load_font("segoeui.ttf", 14)


def arrow(draw, start, end, color="#8A97A8", width=4):
    draw.line((start, end), fill=color, width=width)
    sx, sy = start
    ex, ey = end
    if abs(ex - sx) >= abs(ey - sy):
        sign = 1 if ex > sx else -1
        points = [(ex, ey), (ex - sign * 16, ey - 9), (ex - sign * 16, ey + 9)]
    else:
        sign = 1 if ey > sy else -1
        points = [(ex, ey), (ex - 9, ey - sign * 16), (ex + 9, ey - sign * 16)]
    draw.polygon(points, fill=color)


def elbow(draw, points, color="#8A97A8", width=4):
    draw.line(points, fill=color, width=width, joint="curve")
    arrow(draw, points[-2], points[-1], color, 0)


def box(draw, xy, title, body, fill, outline, accent):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=22, fill=fill, outline=outline, width=2)
    draw.rounded_rectangle((x1, y1, x1 + 10, y2), radius=10, fill=accent)
    tx, ty = x1 + 24, y1 + 18
    draw.text((tx, ty), title, font=BOX_TITLE, fill="#111827")
    y = ty + 30
    wrap_width = max(16, int((x2 - x1 - 48) / 8.5))
    for line in wrap(body, width=wrap_width):
        draw.text((tx, y), line, font=BOX_TEXT, fill="#526071")
        y += 21


def label(draw, xy, text):
    x, y = xy
    bbox = draw.textbbox((0, 0), text, font=SMALL)
    draw.rounded_rectangle((x, y, x + bbox[2] - bbox[0] + 24, y + 27), radius=13, fill="#FFFFFF", outline="#E6EAF0")
    draw.text((x + 12, y + 6), text, font=SMALL, fill="#667085")


def create_png():
    img = Image.new("RGB", (1700, 1000), "#F7F9FC")
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((40, 40, 1660, 960), radius=42, fill="#FFFFFF", outline="#E6EAF0", width=2)

    draw.text((90, 78), "Bolum 6 - BT Destek Chatbot Sistem Mimarisi", font=TITLE, fill="#111827")
    draw.text(
        (92, 138),
        "Kullanici istegi frontend'den backend'e gider; analiz ve bilgi tabani sonucunda yanit tekrar kullaniciya doner.",
        font=SUB,
        fill="#667085",
    )

    y = 330
    boxes = [
        ((90, y, 270, y + 125), "Kullanici", "Kategori secer veya sorununu yazar.", "#EFF6FF", "#BFDBFE", "#2563EB"),
        ((330, y, 540, y + 125), "Frontend", "MVC sayfasi ve JavaScript sohbet arayuzu.", "#F8FAFC", "#D7DEE8", "#475467"),
        ((600, y, 835, y + 125), "Backend / API", "ChatController mesaj ve secim isteklerini karsilar.", "#EEF4FF", "#BFDBFE", "#2563EB"),
        ((895, y, 1135, y + 125), "NLP / Analiz Motoru", "SmartAnalyzer metni analiz eder ve kategori bulur.", "#ECFDF5", "#BBF7D0", "#16A34A"),
        ((1195, y, 1415, y + 125), "Bilgi Tabani", "Kural tabanli cozum adimi secilir.", "#FEFCE8", "#FDE68A", "#CA8A04"),
        ((1475, y, 1610, y + 125), "Yanit", "Cozum veya soru uretilir.", "#F5F3FF", "#DDD6FE", "#7C3AED"),
    ]

    for item in boxes:
        box(draw, *item)

    arrow(draw, (270, y + 62), (330, y + 62))
    arrow(draw, (540, y + 62), (600, y + 62))
    arrow(draw, (835, y + 62), (895, y + 62))
    arrow(draw, (1135, y + 62), (1195, y + 62))
    arrow(draw, (1415, y + 62), (1475, y + 62))

    # Response loop back to frontend and user.
    elbow(draw, [(1542, y + 125), (1542, 560), (435, 560), (435, y + 125)])
    label(draw, (830, 542), "Yanit Frontend'e doner")
    elbow(draw, [(435, 560), (180, 560), (180, y + 125)])
    label(draw, (232, 542), "Kullaniciya gosterilir")

    # Side components, simple and not central.
    box(draw, (895, 650, 1135, 775), "Opsiyonel AI", "Karmasik veya tanimsiz sorunlarda ek sade oneri uretir.", "#FFF7ED", "#FED7AA", "#EA580C")
    box(draw, (1195, 650, 1415, 775), "Ticket Kaydi", "Cozulmeyen sorun JSON dosyasina kaydedilir.", "#FEE2E2", "#FCA5A5", "#DC2626")
    box(draw, (1450, 650, 1610, 775), "Admin Panel", "BT yetkilisi ticket durumunu gunceller.", "#F5F3FF", "#DDD6FE", "#7C3AED")

    elbow(draw, [(1015, y + 125), (1015, 650)])
    label(draw, (930, 590), "gerekirse")
    elbow(draw, [(1305, y + 125), (1305, 650)])
    label(draw, (1238, 590), "cozulmezse")
    arrow(draw, (1415, 712), (1450, 712))

    draw.rounded_rectangle((90, 855, 1610, 905), radius=18, fill="#F8FAFC", outline="#E6EAF0", width=2)
    draw.text((120, 869), "Ozet:", font=BOX_TITLE, fill="#111827")
    draw.text(
        (180, 872),
        "Ana akis: Kullanici -> Frontend -> Backend/API -> NLP Motoru -> Bilgi Tabani -> Yanit -> Frontend -> Kullanici.",
        font=BOX_TEXT,
        fill="#526071",
    )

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
    title.add_run("Bolum 6 - BT Destek Chatbot Sistem Mimarisi")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = subtitle.add_run("Ana sistem akisi ve yardimci bilesenler asagidaki diyagramda gosterilmistir.")
    run.font.name = "Arial"
    run.font.size = Pt(10.5)
    run.font.color.rgb = RGBColor(102, 112, 133)

    doc.add_picture(str(PNG_PATH), width=Inches(6.9))
    doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("Diyagram Aciklamasi", level=1)
    bullets = [
        "Kullanici, frontend uzerinden kategori secer veya sorununu yazar.",
        "Frontend, kullanici istegini Backend/API katmanina JSON olarak gonderir.",
        "Backend/API katmani, oturum bilgilerini ve ilgili servisleri yonetir.",
        "NLP / analiz motoru, serbest metni yorumlayarak kategori ve klasik sorunlari belirler.",
        "Bilgi tabani, ilgili sorun icin kural tabanli cozum adimini secer.",
        "Olusturulan yanit frontend'e doner ve kullaniciya sohbet balonu olarak gosterilir.",
        "Karmasik veya tanimsiz sorunlarda opsiyonel AI servisi destek olur.",
        "Cozulmeyen sorunlar ticket olarak kaydedilir ve admin panelinde takip edilir.",
    ]
    for item in bullets:
        doc.add_paragraph(item, style="List Bullet")

    doc.save(DOCX_PATH)


if __name__ == "__main__":
    create_png()
    create_docx()
    print(DOCX_PATH)
    print(PNG_PATH)
