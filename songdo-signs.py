"""Rebuild the Unity sign atlas with a Korean-capable local font, e.g. Noto Sans KR Bold."""
import base64
import io
from pathlib import Path
import sys
from PIL import Image, ImageDraw, ImageFont

rows = [
    ("734433", "카페", "COFFEE"),
    ("2c5a54", "서점", "BOOKS"),
    ("8f4333", "베이커리", "BAKERY"),
    ("257356", "약국", "PHARMACY"),
    ("16609b", "버스", "BUS STOP"),
    ("134e90", "P", ""),
    ("123655", "송도컨벤시아", "SONGDO CONVENSIA"),
    ("154669", "출구", "EXIT  →"),
    ("116457", "컨벤시아대로", "Convensia-daero"),
    ("116457", "센트럴로", "Central-ro"),
    ("116457", "테크노파크로", "Technopark-ro"),
    ("116457", "하모니로", "Harmony-ro"),
    ("116457", "인천타워대로", "Incheon tower-daero"),
    ("116457", "해돋이로", "Haedoji-ro"),
    ("116457", "아트센터대로", "Art center-daero"),
    ("155794", "송도컨벤시아", "OUTDOOR PARKING"),
]
atlas=Image.new("RGB",(256,1024))
draw=ImageDraw.Draw(atlas)
font=sys.argv[1]
def typeface(size): return ImageFont.truetype(font,size,index=int(sys.argv[2]) if len(sys.argv)>2 else 0)
for i,(bg,label,english) in enumerate(rows):
    y=(15-i)*64
    draw.rectangle((0,y,255,y+63),fill="#"+bg)
    if i!=5: draw.rounded_rectangle((4,y+3,251,y+60),radius=6,outline="#dfe6e3",width=1)
    draw.text((128,y+(21 if english else 32)),label,anchor="mm",font=typeface(31 if english else 58),fill="#f7fafa")
    if english: draw.text((128,y+48),english,anchor="mm",font=typeface(17),fill="#e7edf3")
buf=io.BytesIO()
atlas.save(buf,"PNG",optimize=True)
Path("Assets/Resources/StreetSigns.txt").write_bytes(base64.encodebytes(buf.getvalue()))
