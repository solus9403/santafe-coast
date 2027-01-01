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
rows += [('ae2433', '롯데마트', 'LOTTE MART'), ('234662', '포스코타워 송도', 'POSCO TOWER'), ('23354a', '오라카이 송도파크', 'ORAKAI'), ('333c43', '송도타운', 'SONGDO TOWN'), ('49576a', '자유공간', 'JAYU GONGGAN'), ('236570', '이스트 보트하우스', 'EAST BOAT HOUSE'), ('b33126', '맥도날드', 'McDonald’s'), ('254353', '인천스타트업파크', 'STARTUP PARK'), ('563722', '안스베이커리', 'ANS BAKERY'), ('a02b24', '롯데리아', 'LOTTERIA'), ('095444', '스타벅스', 'STARBUCKS'), ('685223', '이마트 에브리데이', 'emart everyday'), ('421c26', '투썸플레이스', 'A TWOSOME PLACE'), ('14703a', '써브웨이', 'SUBWAY'), ('343a43', '송도 S타워', 'S TOWER'), ('204066', '반도타워', 'BANDO TOWER')]
atlas=Image.new("RGB",(256,2048))
draw=ImageDraw.Draw(atlas)
font=sys.argv[1]
def typeface(size): return ImageFont.truetype(font,size,index=int(sys.argv[2]) if len(sys.argv)>2 else 0)
for i,(bg,label,english) in enumerate(rows):
    y=(31-i)*64
    draw.rectangle((0,y,255,y+63),fill="#"+bg)
    if i!=5: draw.rounded_rectangle((4,y+3,251,y+60),radius=6,outline="#dfe6e3",width=1)
    draw.text((128,y+(21 if english else 32)),label,anchor="mm",font=typeface(min(31,238//len(label)) if english else 58),fill="#f7fafa")
    if english: draw.text((128,y+48),english,anchor="mm",font=typeface(17),fill="#e7edf3")
buf=io.BytesIO()
atlas.save(buf,"PNG",optimize=True)
Path("Assets/Resources/StreetSigns.txt").write_bytes(base64.encodebytes(buf.getvalue()))
