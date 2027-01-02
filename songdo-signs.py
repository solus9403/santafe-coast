"""Rebuild the Unity sign atlas with a Korean-capable local font, e.g. Noto Sans KR Bold."""
import base64
import io
from pathlib import Path
import sys
from PIL import Image, ImageDraw, ImageFont

rows = [
    ("876197","피어봄 의원","피부과   성형외과"),
    ("116457","송도국제대로","Songdogukje-daero"),
    ("3c4d52","GATE  A",""),
    ("896a4c","송도센트럴파크","PRUGIO"),
    ("16609b", "버스", "BUS STOP"),
    ("116457", "송도바이오대로", "Songdobio-daero"),
    ("123655", "송도컨벤시아", "SONGDO CONVENSIA"),
    ("e4ded1", "Hyundai Premium Outlets", ""),
    ("116457", "컨벤시아대로", "Convensia-daero"),
    ("116457", "센트럴로", "Central-ro"),
    ("116457", "테크노파크로", "Technopark-ro"),
    ("116457", "하모니로", "Harmony-ro"),
    ("116457", "인천타워대로", "Incheon tower-daero"),
    ("116457", "해돋이로", "Haedoji-ro"),
    ("116457", "아트센터대로", "Art center-daero"),
    ("26467c", "SAMSUNG BIOLOGICS", ""),
]
rows += [('ae2433', '롯데마트', 'LOTTE MART'), ('234662', '포스코타워 송도', 'POSCO TOWER'), ('23354a', '오라카이 송도파크', 'ORAKAI'), ('333c43', '송도타운', 'SONGDO TOWN'), ('49576a', '자유공간', 'JAYU GONGGAN'), ('236570', '이스트 보트하우스', 'EAST BOAT HOUSE'), ('b33126', '맥도날드', 'McDonald’s'), ('254353', '인천스타트업파크', 'STARTUP PARK'), ('563722', '안스베이커리', 'ANS BAKERY'), ('a02b24', '롯데리아', 'LOTTERIA'), ('095444', '스타벅스', 'STARBUCKS'), ('685223', '이마트 에브리데이', 'emart everyday'), ('421c26', '투썸플레이스', 'A TWOSOME PLACE'), ('14703a', '써브웨이', 'SUBWAY'), ('343a43', '송도 S타워', 'S TOWER'), ('204066', '반도타워', 'BANDO TOWER')]
rows += [
    ("243743", "남문", "SOUTH GATE"), ("243743","서문","WEST GATE"),
    ("243743","북문","NORTH GATE"), ("136153","전기차 충전","EV CHARGING"),
    ("254051","SONGDO CONVENSIA",""), ("31404a","1","HALL"),
    ("31404a","2","HALL"), ("31404a","3","HALL"), ("31404a","4","HALL"),
    ("153951","P   지하주차장","B1   PARKING"), ("30353a","출구","EXIT")]
rows += [("293946",f"B1    {i:02d}","ELEVATOR") for i in range(1,14)]
rows += [("213343","←  출구   EXIT  →",""),("d37320","A · B",""),("7f4b93","C · D",""),("1476ae","E – H",""),("63892b","J – O","")]
rows += [("568025","EV",""),("1265a0","장애인",""),("b08117","경차","")]
atlas=Image.new("RGB",(256,4096))
draw=ImageDraw.Draw(atlas)
font=sys.argv[1]
def typeface(size): return ImageFont.truetype(font,size,index=int(sys.argv[2]) if len(sys.argv)>2 else 0)
for i,(bg,label,english) in enumerate(rows):
    y=(63-i)*64
    draw.rectangle((0,y,255,y+63),fill="#"+bg)
    if 4<=i<15 and i!=5: draw.rounded_rectangle((4,y+3,251,y+60),radius=6,outline="#dfe6e3",width=1)
    if i==36:
        draw.text((128,y+32),label,anchor="mm",font=typeface(23),fill="white")
        continue
    if i in (7,15):
        draw.text((128,y+32),label,anchor="mm",font=typeface(18 if i==7 else 21),fill="#1c2226" if i==7 else "#ffffff")
        continue
    if i in (24,25,26,28,29):
        word={24:"안스베이커리",25:"LOTTERIA",26:"STARBUCKS",28:"A TWOSOME PLACE",29:"SUBWAY"}[i]
        draw.text((128,y+32),word,anchor="mm",font=typeface(min(39,237//len(word) if i==24 else 347//len(word))),fill="#ffe283" if i==29 else "white")
        continue
    draw.text((128,y+(21 if english else 32)),label,anchor="mm",font=typeface(min(31,238//len(label)) if english else min(53,235//len(label))),fill="#f7fafa")
    if english: draw.text((128,y+48),english,anchor="mm",font=typeface(17),fill="#e7edf3")
buf=io.BytesIO()
atlas.save(buf,"PNG",optimize=True)
Path("Assets/Resources/StreetSigns.txt").write_bytes(base64.encodebytes(buf.getvalue()))
