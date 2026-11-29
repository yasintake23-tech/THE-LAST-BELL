"""Generate the physical enamel signs and the reception report."""
from pathlib import Path
import hashlib
import random
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[2] / 'Assets/Environment/Original/Facility'
signs = root / 'Signs'
signs.mkdir(exist_ok=True)
sans = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
mono = '/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf'
captions = [
    'HARPUT  /  TEKNİK SERVİS', 'YETKİSİZ GİRİLMEZ', 'SERVİS GÜZERGÂHI',
    'YÜK ASANSÖRÜ  •  AZAMİ 3200 KG', 'YARDIMCI BESLEME', 'HAREKET',
    'HARPUT / KARŞILAMA', 'BATI BLOĞU', 'DOĞU BLOĞU', 'MERKEZ BLOK',
    'MERKEZ KARŞILAMA\nİdare   •   Derslikler   •   Merkez Blok',
    'ZİYARETÇİ TALİMATLARI\nKayıt için karşılama bankosuna başvurun.\nGüvenlik kapıları yetki gerektirir.',
    'İDARECİ KAPISI', 'KONFERANS SALONU', 'TEKNİK BAKIM', 'İDARE / RESEPSİYON',
    'MERKEZİ KONTROL SİSTEMİ', 'FEŞTEK GÜNCELLEMESİ', 'HARPUT / KONFERANS',
    'ÇIKIŞ', 'HATTES / BAKIM', 'DERSLİKLER', 'SAKLAN',
    *(f'DERSLİK {i:02}' for i in range(1, 14)), 'İDARE 01', 'İDARE 02', 'ARŞİV', 'KAYIT', 'PERSONEL', 'SERVİS',
    '—', *(f'−{i}' for i in range(1, 7)),
    *(f'{i:02}{side}' for i in range(2, 12) for side in 'AB'),
]
for caption in captions:
    lines = caption.splitlines()
    w = max(100, max(len(line) for line in lines) * 31 + 54)
    h = 56 * len(lines) + 44
    image = Image.new('RGB', (w, h), (42, 48, 43))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((4, 4, w-5, h-5), radius=11, outline=(130, 121, 94), width=2)
    for x in (12, w-13):
        for y in (12, h-13):
            draw.ellipse((x-2, y-2, x+2, y+2), fill=(174, 160, 123))
    font = ImageFont.truetype(sans, 42)
    for i, line in enumerate(lines):
        draw.text((w/2, 47 + i*56), line, font=font, fill=(223, 214, 181), anchor='mm')
    r = random.Random(caption)
    for i in range(w*h//95):
        x, y = r.randrange(w), r.randrange(h)
        a = image.getpixel((x,y))
        draw.point((x,y), tuple(max(0, t-r.randint(3,28)) for t in a))
    image.save(signs/(hashlib.sha256(caption.encode()).hexdigest()[:16]+'.png'))

body = '2 gündür burda çalışıyorum çalışanlar bana çok garip davranıyor neyin olup olmadığını bilmiyorum ama her şey fazla ürkünç sebebini kesinlikle bilmiyorum umarım başımıza bir şey gelmez.'
page = Image.new('RGB', (900, 1200), (221, 207, 169))
draw = ImageDraw.Draw(page)
r = random.Random(1)
for i in range(36000):
    x, y = r.randrange(900), r.randrange(1200)
    k = r.randrange(-16, 12)
    draw.point((x,y), (221+k, 207+k, 169+k))
draw.rectangle((52, 52, 848, 1148), outline=(163,147,115), width=2)
draw.text((90, 111), 'Rapor 1: Resepsiyon', fill=(47,40,30), font=ImageFont.truetype(mono, 48))
draw.line((90,192,810,192), fill=(83,72,51), width=2)
font = ImageFont.truetype(mono, 31)
line = ''
y = 265
for word in body.split():
    candidate = (line+' '+word).strip()
    if draw.textlength(candidate, font=font) > 710:
        draw.text((90,y),line,font=font,fill=(42,36,29))
        line = word
        y += 54
    else: line = candidate
draw.text((90,y),line,font=font,fill=(42,36,29))
draw.text((90,940),'Yazan:',font=font,fill=(42,36,29))
for i in range(12):
    draw.line([(228+x*28, 944+r.randrange(-10,20)) for x in range(12)], fill=(21,19,18), width=7)
page.save(root/'Reception_Report.png')
