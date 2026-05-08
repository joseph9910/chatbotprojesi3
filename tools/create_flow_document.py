from pathlib import Path
from textwrap import wrap

from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.section import WD_SECTION_START
from docx.shared import Cm, Inches, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn


ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
DOCS.mkdir(exist_ok=True)

PNG_PATH = DOCS / "bt-destek-chatbot-akis-semasi.png"
DOCX_PATH = DOCS / "bt-destek-chatbot-calisma-mantigi.docx"


def font(name: str, size: int):
    candidates = [
        Path("C:/Windows/Fonts") / name,
        Path("C:/Windows/Fonts/segoeui.ttf"),
        Path("C:/Windows/Fonts/arial.ttf"),
    ]
    for candidate in candidates:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


FONT_TITLE = font("segoeuib.ttf", 46)
FONT_SUB = font("segoeui.ttf", 23)
FONT_BOX = font("segoeuib.ttf", 22)
FONT_SMALL = font("segoeui.ttf", 18)
FONT_TINY = font("segoeui.ttf", 16)


def rounded_box(draw, xy, fill, outline, title, body=None, accent=None, width=3):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=28, fill=fill, outline=outline, width=width)
    if accent:
        draw.rounded_rectangle((x1, y1, x1 + 12, y2), radius=14, fill=accent)

    tx = x1 + 28
    ty = y1 + 22
    draw.text((tx, ty), title, font=FONT_BOX, fill="#182230")
    if body:
        lines = []
        for part in body.split("\n"):
            lines.extend(wrap(part, width=34) or [""])
        y = ty + 38
        for line in lines[:4]:
            draw.text((tx, y), line, font=FONT_SMALL, fill="#526071")
            y += 24


def pill(draw, xy, text, fill, color):
    draw.rounded_rectangle(xy, radius=20, fill=fill)
    x1, y1, x2, y2 = xy
    bbox = draw.textbbox((0, 0), text, font=FONT_TINY)
    draw.text((x1 + (x2 - x1 - (bbox[2] - bbox[0])) / 2, y1 + 10), text, font=FONT_TINY, fill=color)


def arrow(draw, start, end, color="#8A97A8", width=4):
    draw.line((start, end), fill=color, width=width)
    ex, ey = end
    sx, sy = start
    if abs(ex - sx) > abs(ey - sy):
        sign = 1 if ex > sx else -1
        points = [(ex, ey), (ex - sign * 18, ey - 10), (ex - sign * 18, ey + 10)]
    else:
        sign = 1 if ey > sy else -1
        points = [(ex, ey), (ex - 10, ey - sign * 18), (ex + 10, ey - sign * 18)]
    draw.polygon(points, fill=color)


def elbow_arrow(draw, points, color="#8A97A8", width=4):
    draw.line(points, fill=color, width=width, joint="curve")
    start = points[-2]
    end = points[-1]
    ex, ey = end
    sx, sy = start
    if abs(ex - sx) > abs(ey - sy):
        sign = 1 if ex > sx else -1
        head = [(ex, ey), (ex - sign * 18, ey - 10), (ex - sign * 18, ey + 10)]
    else:
        sign = 1 if ey > sy else -1
        head = [(ex, ey), (ex - 10, ey - sign * 18), (ex + 10, ey - sign * 18)]
    draw.polygon(head, fill=color)


def create_png():
    img = Image.new("RGB", (1700, 1180), "#F7F9FC")
    draw = ImageDraw.Draw(img)

    draw.rounded_rectangle((40, 40, 1660, 1140), radius=42, fill="#FFFFFF", outline="#E6EAF0", width=2)
    draw.text((90, 78), "BT Destek Chatbot Calisma Mantigi", font=FONT_TITLE, fill="#111827")
    draw.text(
        (92, 142),
        "Kullanici kategori secebilir veya sorununu yazar; sistem once cozum dener, gerekirse ticket olusturur.",
        font=FONT_SUB,
        fill="#667085",
    )

    pill(draw, (1110, 82, 1510, 128), "Mezuniyet projesi akis semasi", "#EEF4FF", "#2563EB")

    # Entry
    rounded_box(draw, (95, 230, 370, 360), "#F8FAFC", "#D7DEE8", "1. Baslangic", "Chatbot acilir ve kullaniciyi karsilar.", "#2563EB")
    rounded_box(draw, (500, 230, 775, 360), "#F8FAFC", "#D7DEE8", "2. Giris secimi", "Kullanici iki yoldan birini secer.", "#7C3AED")
    arrow(draw, (370, 295), (500, 295))

    # Two clean branches
    rounded_box(draw, (160, 470, 490, 620), "#EFF6FF", "#BFDBFE", "A) Kategori secer", "Yazici, ag, sifre, yazilim veya donanim secilir.", "#2563EB")
    rounded_box(draw, (625, 470, 955, 620), "#F5F3FF", "#DDD6FE", "B) Sorununu yazar", "Kullanici problemi kendi cumleleriyle anlatir.", "#7C3AED")
    arrow(draw, (580, 360), (325, 470))
    arrow(draw, (660, 360), (790, 470))

    rounded_box(draw, (160, 710, 490, 860), "#ECFDF5", "#BBF7D0", "Tani sorulari", "Kategoriye gore kisa sorular sorulur.", "#16A34A")
    rounded_box(draw, (625, 710, 955, 860), "#ECFDF5", "#BBF7D0", "Metin analizi", "Klasik sorun ve kategori otomatik bulunur.", "#16A34A")
    arrow(draw, (325, 620), (325, 710))
    arrow(draw, (790, 620), (790, 710))

    # Engine and result line
    rounded_box(draw, (1085, 590, 1435, 755), "#FFF7ED", "#FED7AA", "Cozum motoru", "Kural tabanli bilgi bankasi kullanilir.\nKarmasik sorunlarda AI destek olur.", "#EA580C")
    elbow_arrow(draw, [(490, 785), (540, 785), (540, 905), (1045, 905), (1045, 650), (1085, 650)])
    arrow(draw, (955, 785), (1085, 695))

    rounded_box(draw, (1085, 835, 1435, 980), "#F8FAFC", "#D7DEE8", "Sonuc kontrolu", "Kullanici cozuldu veya devam edelim der.", "#475467")
    arrow(draw, (1260, 755), (1260, 835))

    # Outcome boxes, separated
    rounded_box(draw, (650, 970, 980, 1100), "#FEFCE8", "#FDE68A", "Sorun devam ederse", "Alternatif guvenli adimlar denenir.", "#CA8A04")
    rounded_box(draw, (1085, 1010, 1435, 1130), "#FEE2E2", "#FCA5A5", "Cozulmezse ticket", "Talep olusturulur ve admin panelde takip edilir.", "#DC2626")
    arrow(draw, (1085, 915), (980, 1035), "#A0AEC0")
    arrow(draw, (1260, 980), (1260, 1010), "#A0AEC0")

    # Bottom note
    draw.rounded_rectangle((95, 1030, 580, 1100), radius=24, fill="#F8FAFC", outline="#E6EAF0", width=2)
    draw.text((125, 1050), "Not:", font=FONT_BOX, fill="#182230")
    draw.text((178, 1054), "Chatbot hemen ticket acmaz; once cozum dener.", font=FONT_SMALL, fill="#526071")

    img.save(PNG_PATH, quality=95)


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_cell_text(cell, text, bold=False):
    cell.text = ""
    p = cell.paragraphs[0]
    run = p.add_run(text)
    run.bold = bold
    run.font.name = "Arial"
    run.font.size = Pt(10.5)
    run.font.color.rgb = RGBColor(16, 24, 40)


def create_docx():
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Cm(1.7)
    section.bottom_margin = Cm(1.7)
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
    styles["Heading 2"].font.name = "Arial"
    styles["Heading 2"].font.size = Pt(12)
    styles["Heading 2"].font.bold = True

    header = section.header.paragraphs[0]
    header.text = "BT Destek Chatbot | Calisma Mantigi"
    header.runs[0].font.name = "Arial"
    header.runs[0].font.size = Pt(9)
    header.runs[0].font.color.rgb = RGBColor(102, 112, 133)

    title = doc.add_paragraph(style="Title")
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.add_run("BT Destek Chatbot Calisma Mantigi")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = subtitle.add_run("Kullanici kategori secebilir veya sorununu yazabilir; sistem once cozum dener, gerekirse ticket olusturur.")
    run.font.name = "Arial"
    run.font.size = Pt(11)
    run.font.color.rgb = RGBColor(102, 112, 133)

    doc.add_paragraph()
    doc.add_picture(str(PNG_PATH), width=Inches(6.9))
    doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("Sistemin Temel Mantigi", level=1)
    for text in [
        "Kullanici chatbot ekranini actiginda iki farkli yoldan destek alabilir: hazir kategorilerden secim yapabilir veya sorununu kendi cumleleriyle yazabilir.",
        "Kategori secilirse chatbot ilgili alana gore tani sorulari sorar ve kural tabanli cozum adimlari onerir.",
        "Sorun serbest metin olarak yazilirsa sistem once klasik sorunlari tanimaya calisir. Ornegin kagit sikismasi, VPN kopmasi veya Outlook acilmamasi gibi sorunlarda dogrudan cozum adimi verir.",
        "Sorun karmasik veya tanimsizsa, API anahtari varsa AI destekli analiz devreye girer. API yoksa kural tabanli akis kesintisiz devam eder.",
        "Chatbot hemen ticket acmaz. Once guvenli ve kullanicinin anlayabilecegi cozum adimlari dener. Cozum basarisiz olursa alternatif adimlar onerir.",
        "Birden fazla denemeden sonra sorun cozulmezse ticket olusturulur ve admin panelinde takip edilir.",
    ]:
        p = doc.add_paragraph(style="List Bullet")
        p.add_run(text)

    doc.add_heading("Akis Adimlari", level=1)
    table = doc.add_table(rows=1, cols=3)
    table.style = "Table Grid"
    headers = ["Adim", "Ne Olur?", "Projedeki Karsiligi"]
    for index, header_text in enumerate(headers):
        set_cell_text(table.rows[0].cells[index], header_text, bold=True)
        set_cell_shading(table.rows[0].cells[index], "EEF4FF")

    rows = [
        ("1", "Kullanici chatbot ekranini acar.", "Views/Home/Index.cshtml"),
        ("2A", "Kullanici kategori secer.", "TroubleshootingEngine.ProcessCategory"),
        ("2B", "Kullanici sorununu yazar.", "SmartAnalyzerService.AnalyzeUserMessage"),
        ("3", "Sistem kategori veya klasik sorun algilar.", "SmartAnalyzerService.DetectIssue"),
        ("4", "Chatbot guvenli cozum adimlarini gosterir.", "TroubleshootingEngine"),
        ("5", "Kullanici cozuldu veya devam edelim der.", "ChatController select akisleri"),
        ("6", "Sorun devam ederse alternatif adimlar denenir.", "SmartAnalyzerService.GetAlternativeSolution"),
        ("7", "Cozulmezse ticket olusturulur.", "TicketService"),
        ("8", "Admin panelinde durum takip edilir.", "TicketsController / Views/Tickets"),
    ]

    for row in rows:
        cells = table.add_row().cells
        for index, text in enumerate(row):
            set_cell_text(cells[index], text, bold=index == 0)
        set_cell_shading(cells[0], "F8FAFC")

    doc.add_heading("Kullanici Acisindan Basit Senaryo", level=1)
    scenario = doc.add_paragraph()
    scenario.add_run("Ornek: ").bold = True
    scenario.add_run("Kullanici 'yazicida kagit sikismasi sorunu' yazar. Chatbot bunu yazici kategorisinde klasik bir sorun olarak tanir ve once kagit sikismasi kontrolu adimlarini verir. Kullanici sorun cozulmediyse 'Hayir, devam edelim' secer. Chatbot alternatif adimlar dener; sonuc alinamazsa ticket olusturur.")

    doc.add_heading("Sunumda Vurgulanacak Nokta", level=1)
    callout = doc.add_paragraph()
    callout.add_run("Bu proje sadece mesajlasan bir chatbot degildir. ").bold = True
    callout.add_run("Kural tabanli sorun giderme, opsiyonel AI destegi, ticket olusturma ve admin paneli ile mini bir BT destek sistemi gibi calisir.")

    doc.save(DOCX_PATH)


if __name__ == "__main__":
    create_png()
    create_docx()
    print(DOCX_PATH)
    print(PNG_PATH)
