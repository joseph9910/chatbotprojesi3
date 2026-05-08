from pathlib import Path
from textwrap import wrap

from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
DOCS.mkdir(exist_ok=True)

PNG_PATH = DOCS / "bt-destek-chatbot-mimari-diyagram.png"
DOCX_PATH = DOCS / "bt-destek-chatbot-mimari-diyagram.docx"


def load_font(name: str, size: int):
    for candidate in [
        Path("C:/Windows/Fonts") / name,
        Path("C:/Windows/Fonts/segoeui.ttf"),
        Path("C:/Windows/Fonts/arial.ttf"),
    ]:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


FONT_TITLE = load_font("segoeuib.ttf", 42)
FONT_SUB = load_font("segoeui.ttf", 22)
FONT_BOX = load_font("segoeuib.ttf", 21)
FONT_TEXT = load_font("segoeui.ttf", 17)
FONT_SMALL = load_font("segoeui.ttf", 15)


def draw_box(draw, xy, title, body, fill, outline, accent):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=24, fill=fill, outline=outline, width=2)
    draw.rounded_rectangle((x1, y1, x1 + 12, y2), radius=12, fill=accent)
    tx, ty = x1 + 28, y1 + 20
    draw.text((tx, ty), title, font=FONT_BOX, fill="#111827")
    y = ty + 36
    wrap_width = max(18, int((x2 - x1 - 58) / 9))
    for line in wrap(body, width=wrap_width):
        draw.text((tx, y), line, font=FONT_TEXT, fill="#526071")
        y += 23


def draw_group(draw, xy, title, fill="#FFFFFF"):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=30, fill=fill, outline="#D9E0EA", width=2)
    draw.text((x1 + 24, y1 + 18), title, font=FONT_BOX, fill="#344054")


def arrow(draw, start, end, label=None):
    color = "#8A97A8"
    draw.line((start, end), fill=color, width=4)
    sx, sy = start
    ex, ey = end
    if abs(ex - sx) >= abs(ey - sy):
        sign = 1 if ex > sx else -1
        head = [(ex, ey), (ex - sign * 17, ey - 9), (ex - sign * 17, ey + 9)]
    else:
        sign = 1 if ey > sy else -1
        head = [(ex, ey), (ex - 9, ey - sign * 17), (ex + 9, ey - sign * 17)]
    draw.polygon(head, fill=color)
    if label:
        lx = (sx + ex) / 2
        ly = (sy + ey) / 2 - 24
        bbox = draw.textbbox((0, 0), label, font=FONT_SMALL)
        draw.rounded_rectangle((lx - 12, ly - 6, lx + (bbox[2] - bbox[0]) + 12, ly + 24), radius=12, fill="#FFFFFF", outline="#E6EAF0")
        draw.text((lx, ly), label, font=FONT_SMALL, fill="#667085")


def elbow_arrow(draw, points, label=None):
    color = "#8A97A8"
    draw.line(points, fill=color, width=4, joint="curve")
    start = points[-2]
    end = points[-1]
    sx, sy = start
    ex, ey = end
    if abs(ex - sx) >= abs(ey - sy):
        sign = 1 if ex > sx else -1
        head = [(ex, ey), (ex - sign * 17, ey - 9), (ex - sign * 17, ey + 9)]
    else:
        sign = 1 if ey > sy else -1
        head = [(ex, ey), (ex - 9, ey - sign * 17), (ex + 9, ey - sign * 17)]
    draw.polygon(head, fill=color)
    if label:
        lx, ly = points[len(points) // 2]
        draw.text((lx + 10, ly - 28), label, font=FONT_SMALL, fill="#667085")


def create_png():
    img = Image.new("RGB", (1650, 980), "#F7F9FC")
    draw = ImageDraw.Draw(img)

    draw.rounded_rectangle((40, 40, 1610, 940), radius=42, fill="#FFFFFF", outline="#E6EAF0", width=2)
    draw.text((90, 78), "BT Destek Chatbot Mimari Diyagrami", font=FONT_TITLE, fill="#111827")
    draw.text((92, 138), "Sade sistem akisi: kullanici, web/API katmani, destek servisleri ve ticket kaydi.", font=FONT_SUB, fill="#667085")

    # Column groups
    draw_group(draw, (90, 225, 430, 825), "1. Kullanici Katmani", "#F8FAFC")
    draw_group(draw, (510, 225, 890, 825), "2. Web / API Katmani", "#FFFFFF")
    draw_group(draw, (970, 225, 1560, 825), "3. Servisler ve Veri", "#FFFFFF")

    # User layer
    draw_box(draw, (125, 315, 395, 455), "Kullanici", "Kategori secer veya sorununu yazar.", "#FFFFFF", "#D7DEE8", "#2563EB")
    draw_box(draw, (125, 565, 395, 705), "Chat Arayuzu", "MVC sayfasi ve JavaScript sohbet ekrani.", "#FFFFFF", "#D7DEE8", "#2563EB")
    arrow(draw, (255, 455), (255, 565))

    # API layer
    draw_box(draw, (545, 315, 855, 455), "ChatController", "Mesaj, kategori, dil ve ticket isteklerini karsilar.", "#EFF6FF", "#BFDBFE", "#2563EB")
    draw_box(draw, (545, 565, 855, 705), "Session + Language", "Dil, kategori ve denenen adimlar tutulur.", "#F8FAFC", "#D7DEE8", "#475467")

    arrow(draw, (395, 635), (545, 385))
    arrow(draw, (695, 455), (695, 565))

    # Services layer
    draw_box(draw, (1005, 285, 1275, 420), "SmartAnalyzer", "Metni analiz eder ve klasik sorunlari bulur.", "#ECFDF5", "#BBF7D0", "#16A34A")
    draw_box(draw, (1005, 475, 1275, 610), "TroubleshootingEngine", "Kural tabanli cozum adimlarini uretir.", "#ECFDF5", "#BBF7D0", "#16A34A")
    draw_box(draw, (1320, 285, 1525, 420), "AI Servisi", "Opsiyonel AI destegi verir.", "#FFF7ED", "#FED7AA", "#EA580C")
    draw_box(draw, (1320, 475, 1525, 610), "TicketService", "Cozulmeyen sorunlari kaydeder.", "#FEE2E2", "#FCA5A5", "#DC2626")
    draw_box(draw, (1125, 690, 1415, 790), "App_Data/tickets.json", "Demo ticket verileri burada tutulur.", "#FEFCE8", "#FDE68A", "#CA8A04")

    arrow(draw, (855, 385), (1005, 352))
    arrow(draw, (1140, 420), (1140, 475))
    arrow(draw, (1275, 352), (1320, 352))
    arrow(draw, (1275, 542), (1320, 542))
    arrow(draw, (1422, 610), (1300, 690))
    elbow_arrow(draw, [(1005, 542), (940, 542), (940, 385), (855, 385)])

    # Admin access to tickets
    draw_box(draw, (545, 725, 855, 805), "Admin Panel", "Ticket takibi yapar.", "#F5F3FF", "#DDD6FE", "#7C3AED")
    elbow_arrow(draw, [(1270, 790), (1270, 850), (700, 850), (700, 805)])

    draw.rounded_rectangle((90, 860, 1560, 905), radius=18, fill="#F8FAFC", outline="#E6EAF0", width=2)
    draw.text((120, 872), "Ozet:", font=FONT_BOX, fill="#111827")
    draw.text((180, 876), "Kullanici web arayuzunden istek gonderir; API servisleri calistirir; cozulmeyen sorunlar JSON ticket kaydina duser.", font=FONT_TEXT, fill="#526071")

    img.save(PNG_PATH, quality=95)


def create_docx():
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Cm(1.6)
    section.bottom_margin = Cm(1.6)
    section.left_margin = Cm(1.8)
    section.right_margin = Cm(1.8)

    styles = doc.styles
    styles["Normal"].font.name = "Arial"
    styles["Normal"].font.size = Pt(11)
    styles["Title"].font.name = "Arial"
    styles["Title"].font.size = Pt(22)
    styles["Title"].font.bold = True
    styles["Heading 1"].font.name = "Arial"
    styles["Heading 1"].font.size = Pt(15)
    styles["Heading 1"].font.bold = True

    header = section.header.paragraphs[0]
    header.text = "BT Destek Chatbot | Mimari Diyagram"
    header.runs[0].font.name = "Arial"
    header.runs[0].font.size = Pt(9)
    header.runs[0].font.color.rgb = RGBColor(102, 112, 133)

    title = doc.add_paragraph(style="Title")
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.add_run("BT Destek Chatbot Mimari Diyagrami")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = subtitle.add_run("Sistemin ana bilesenleri ve veri akisi sade bir mimari sema ile gosterilmistir.")
    run.font.name = "Arial"
    run.font.size = Pt(11)
    run.font.color.rgb = RGBColor(102, 112, 133)

    doc.add_paragraph()
    pic = doc.add_picture(str(PNG_PATH), width=Inches(6.9))
    doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("Kisa Aciklama", level=1)
    bullets = [
        "Kullanici ana ekranda kategori secebilir veya sorununu kendi cumleleriyle yazabilir.",
        "ChatController, kullanicidan gelen istekleri API katmaninda karsilar.",
        "SmartAnalyzerService serbest metni analiz eder ve klasik sorunlari tanir.",
        "TroubleshootingEngine kural tabanli soru ve cozum adimlarini uretir.",
        "AI servisi sadece karmasik veya tanimsiz sorunlarda, API anahtari varsa destek olur.",
        "Sorun cozulmezse TicketService destek talebini App_Data/tickets.json dosyasina kaydeder.",
        "Admin paneli ticket listesini ve durum guncellemelerini yonetir.",
    ]
    for item in bullets:
        doc.add_paragraph(item, style="List Bullet")

    doc.save(DOCX_PATH)


if __name__ == "__main__":
    create_png()
    create_docx()
    print(DOCX_PATH)
    print(PNG_PATH)
