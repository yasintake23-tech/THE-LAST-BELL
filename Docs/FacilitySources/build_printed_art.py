"""Generate the physical enamel signs and the reception report."""
from pathlib import Path
import argparse
import hashlib
import random

root = Path(__file__).resolve().parents[2] / 'Assets/Environment/Original/Facility'
signs = root / 'Signs'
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
transit_captions = [
    'SERVİS GEÇİDİ\nANA MERKEZ',
    'ANA MERKEZ',
    'YETKİSİZ GİRİLMEZ',
    'YERALTI AKTARMA İSTASYONU',
    *(f'KAPI {i:02}' for i in range(1, 5)),
]

metro_captions = [
    'METRO KONTROL MERKEZİ',
    'ENERJİ ODASI',
    'ELEKTRİK DAĞITIM MERKEZİ',
    'GÜZERGÂH KONTROL MERKEZİ',
    'RAY BAKIM SERVİSİ',
    'AYDINLATMA',
    'GÜVENLİK SİSTEMLERİ',
    'METRO GÜÇ HATTI',
    'BAŞLATMA SIRASI\n1. AYDINLATMA    2. GÜVENLİK SİSTEMLERİ    3. METRO GÜÇ HATTI',
]

parser = argparse.ArgumentParser(description=__doc__)
selection = parser.add_mutually_exclusive_group()
selection.add_argument('--metro-only', action='store_true', help='Select only the Metro Expansion signs.')
selection.add_argument('--transit-only', action='store_true', help='Select only the transit signs.')
parser.add_argument('--check', action='store_true', help='Check that the selected signs and metadata exist; do not regenerate.')
args = parser.parse_args()
if args.metro_only:
    captions = metro_captions
elif args.transit_only:
    captions = transit_captions
else:
    captions = list(dict.fromkeys(captions + transit_captions + metro_captions))


def sign_path(caption):
    return signs / (hashlib.sha256(caption.encode('utf-8')).hexdigest()[:16] + '.png')


if args.check:
    missing = []
    for caption in captions:
        asset = sign_path(caption)
        if not asset.is_file() or not Path(str(asset) + '.meta').is_file():
            missing.append(f'{caption!r} ({asset.relative_to(root)})')
    if missing:
        parser.exit(1, 'Missing printed signs or metadata:\n' + '\n'.join(missing) + '\n')
    print(f'{len(captions)} printed signs and metadata verified.')
    raise SystemExit(0)

from PIL import Image, ImageDraw, ImageFont

signs.mkdir(exist_ok=True)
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
    asset = sign_path(caption)
    if not (args.transit_only or args.metro_only) or not asset.exists():
        image.save(asset)

if args.transit_only or args.metro_only:
    raise SystemExit(0)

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
