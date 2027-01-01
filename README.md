# Santa Fe Coast · 송도 도심 드라이브

[웹에서 플레이](https://santafe-coast-drive.pbw9403.chatgpt.site/) · [야간 주행](https://santafe-coast-drive.pbw9403.chatgpt.site/?night) · [해안도로](https://santafe-coast-drive.pbw9403.chatgpt.site/?coast=1) · [제작 정보](Player/credits.txt)

송도컨벤시아 야외 주차장에서 시작하는 Unity 운전 시뮬레이터입니다. **싼타페, 투싼, 제네시스 GV80, 뷰익 일렉트라 E7** 네 대가 나란히 서 있습니다. 원하는 차의 왼쪽 앞문으로 걸어가세요. 화면에 차종과 탑승 안내가 뜨면 **E**를 눌러 운전석에 앉습니다. 다른 차를 타려면 문을 열 공간이 있는 곳에 정차한 뒤 E로 내려서 이동하세요. 차마다 주차 위치와 도색이 따로 유지됩니다.

송도 센트럴파크와 수로 주변의 도로망, 건물 윤곽, 녹지와 버스 정류장은 지도 데이터를 바탕으로 만들었습니다. 도로 폭, 건물 높이와 외관, 상점, 가로등, 주차장은 게임에 맞게 재구성했습니다. 도로 경계와 주차 차량을 통과할 수 있고 건물 윤곽에서만 차량을 정지시킵니다. 지도 밖에서는 R로 복귀하세요. [KPF의 컨벤시아 자료](https://www.kpf.com/project/convensia-convention-center)를 참조해 지붕과 유리 입면을 구성했습니다. 움직이는 다른 차량이나 보행자는 없습니다.

## 조작

PC의 키보드와 마우스를 사용합니다. 시작하면 마우스 포인터가 숨겨집니다. 포인터 고정이 풀리면 게임 화면 중앙을 클릭하세요.

| 입력 | 동작 |
| --- | --- |
| W A S D 또는 방향키 | 걷기, 탑승 후 전진·후진과 조향 |
| 왼쪽 Shift | 달리기 |
| E / Space | 운전석 승하차 / 제동 |
| 마우스 이동 / 휠 | 둘러보기 / 외관 회전 시점의 거리 조절 |
| C / F | 운전석·외관 회전·추적 시점 전환 / 운전석·추적 시점 정면 보기 |
| [ / ] | 이전 색상 / 다음 색상 |
| Tab | 포인터 고정 해제·재개, 시간대와 마우스 감도 설정 |
| M | 탑승 후 웹 주행 지도 켜기·끄기. 민트색 화살표는 내 차, 주황색 점은 출발 위치입니다. |
| H | 야간 하향등·상향등 전환 |
| R | 모든 차량과 보행자를 시작 위치로 복귀 |

Tab을 누르면 화면의 색상 견본을 클릭할 수 있습니다. 05:00부터 23:00까지 15분 단위로 시간을 설정할 수 있고, 감도는 0.25~3배 범위에서 브라우저에 저장됩니다. 해가 낮아지면 차량 조명과 가로등이 켜집니다. 계기판은 속도와 이동 방향에 따라 P·D·R을 표시합니다.

## 차량과 참조 자료

차체는 solus9403이 Meshy에서 제작한 모델을 사용합니다. 운전석 문, 유리, 바퀴와 스티어링 휠을 분리해 움직일 수 있게 만들고, Meshy 멀티뷰로 생성한 차종별 운전대와 대시보드에 좌석과 문 안쪽 마감재를 더했습니다. 정적 내비게이션 화면과 별도로 운전대 뒤의 계기판은 주행 중 갱신됩니다. 도장과 실내에는 기본 색상, 노멀, 금속성·거칠기 맵을 사용합니다.

| 차종 | 외장색 참고 | 차체 제원 |
| --- | --- | --- |
| 현대 싼타페 | 현대자동차 더 뉴 싼타페 갤러리, 9색과 Meshy 원본 | 기존 싼타페 모델 |
| 현대 투싼 | [현대자동차 8색](https://www.hyundai.com/kr/ko/e/vehicles/the-all-new-tucson/intro) | [국내 제원표](https://org1.hyundai.com/contents/repn-car/catalog/spec/tucson-27fc-spec.pdf) |
| 제네시스 GV80 | [제네시스 13색](https://www.genesis.com/kr/ko/models/gv80) | [국내 사용 설명서](https://ownersmanual.genesis.com/full_webhelp/JX/2027/ko_KR/idc9efbe01e13.html) |
| 뷰익 일렉트라 E7 | [상하이GM 7색](https://sgmsupply.portal.covisint.com/fr/-/1207033?inheritRedirect=true) · [색상 견본](https://car.autohome.com.cn/diandongche/series-8510-0-0-1.5-2-0-0-1.html) | [중국 판매 사양](https://www.autohome.com.cn/x/hq-35247296.html) |

E7 실내는 [뷰익 공개 사진](https://www.carscoops.com/2026/04/buick-electra-e7-teaser/)과 [Kolesa](https://www.kolesa.ru/news/novyi-krossover-buick-electra-e7-predlozen-v-dvux-variantax-moshhnosti), [易车](https://photo.yiche.com/photo/show_12175_13833083/)에 실린 정면과 양쪽 측면 사진을 참조했습니다. 제조사와 무관한 비공식 프로젝트입니다. 차량 형상, 색상과 주행 특성은 화면 체험용 근사치이며 E7 색상명은 한국어로 옮겼습니다.

## 로컬 실행과 웹 빌드

Unity Hub에서 Unity 6000.7.0f1과 Web Build Support를 설치합니다. 저장소 루트를 프로젝트로 열고 `Assets/Coast.unity`에서 재생합니다. 기본 렌더 파이프라인을 사용합니다.

macOS에서는 편집기를 닫고 저장소 루트에서 실행하세요. Unity를 다른 경로에 설치했다면 실행 파일 경로를 환경 변수 `UNITY`에 지정합니다.

```sh
python3 -m venv ../coast-tools
source ../coast-tools/bin/activate
python3 -m pip install numpy==2.0.2 meshoptimizer==0.2.30a0
bash build-web.sh
python3 package-web.py
python3 -m http.server 8080 --directory dist
```

WebGL 2와 DecompressionStream을 지원하는 데스크톱 브라우저에서 [로컬 플레이어](http://localhost:8080)를 엽니다. 정적 호스팅에는 `dist` 전체를 올립니다. 배포 폴더는 `python3 package-web.py 경로`로 바꿀 수 있습니다.

- [Drive.cs](Assets/Drive.cs)는 보행과 차량 조작, 시점, 도색을 담당하고 [Tucson.cs](Assets/Tucson.cs)는 투싼·GV80·E7의 차체와 실내 조립을 담당합니다.
- [City.cs](Assets/City.cs)는 [송도 지도 데이터](Assets/Resources/Songdo.txt)를 읽어 도로와 건물을 배치합니다. 지도와 표지판은 저장소에 포함되어 있어 빌드할 때 따로 내려받을 필요가 없습니다.
- 지도를 다시 만들려면 `numpy`, `shapely>=2`, `mapbox-earcut`을 설치하고 [songdo.py](songdo.py)에 명시된 범위의 OSM XML 파일로 `python3 songdo.py songdo.osm`을 실행합니다. 표지판은 Pillow와 한글 글꼴을 준비한 뒤 `python3 songdo-signs.py 글꼴경로`로 생성합니다.
- [웹 빌드](build-web.sh)는 싼타페의 메시를 간소화하고 정점별 주변광 차폐를 계산한 뒤 원본 `Car.bytes`를 복원합니다. [패키징](package-web.py)은 Unity 빌드 파일을 분할하고 웹 플레이어와 함께 배치합니다.

## 웹 성능과 테스트

기본 해상도는 1920×1080입니다. 상단 메뉴에서 900p, 720p, 540p도 선택할 수 있습니다. 일반 화면의 FPS는 브라우저 화면 갱신 빈도이며, 실제 성능은 기기와 시점에 따라 달라집니다.

테스트 주소를 열고 시작하기를 누른 뒤 탭을 앞에 두세요. 자동 테스트에서는 포인터를 고정하지 않습니다.

| 주소 뒤에 붙일 값 | 검사 내용 |
| --- | --- |
| `?test=enter&car=tucson` | 투싼 운전석까지 접근 후 승차 |
| `?test=drive&car=gv80&night` | GV80 야간 승차, 3초 가속 중 평균 FPS, 제동 후 속도 |
| `?test=drive&car=e7&route=east` | 주차장에서 두 번 우회전해 동쪽 진출로까지 주행 후 제동 |
| `?test=close&car=e7` | E7 옆에서 3초 준비 후 정지·이동 각각 5초간 Unity 프레임 측정 |
| `?test=paint` / `?test=paint-open` | 운전석 문을 닫거나 연 상태의 도장 |
| `?test=sea` | 기존 해안도로의 수면과 반사 |

차량 테스트에서 `car`를 생략하면 싼타페를 사용합니다. `&night`를 추가하면 22시에 시작합니다.

## 이용 조건

직접 작성한 코드는 [MIT](LICENSE), Shadowline 기반 부품은 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), Poly Haven 환경 텍스처는 CC0입니다. 상표와 차량 디자인 권리는 각 권리자에게 있습니다. 재배포할 때 [에셋 출처와 변경 내역](Player/credits.txt)을 보존하세요.

송도 지도 데이터 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). 도로, 건물 윤곽 등을 추출하고 단순화한 [지도 데이터](Assets/Resources/Songdo.txt)에도 [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/)이 적용됩니다.

### 송도 원경과 외장 점검

송도 웹 버전은 도로와 건물을 최대 2.6km, 가로 시설을 315m, 근거리 수목을 165m까지 표시합니다. 카메라의 원거리 절단면은 2.9km입니다. 지도는 컨벤시아 주차장 기준 X −1,500~825m, Z −2,850~1,525m 범위입니다. 송도국제대로의 현대프리미엄아울렛 송도점과 송도바이오대로의 삼성바이오로직스 앞 도로까지 연결됩니다. 차도별 중심선을 합한 길이는 약 120km이며 왕복 분리도로는 각 방향을 별도로 계산했습니다. OSM 건물 윤곽, 높이와 층수를 사용하고 누락된 높이나 세부 입면은 추정했습니다. 지도상의 신호 지점을 도로 진행 방향에 투영하고 게임 시간에 맞춰 교차 방향으로 점등합니다. 실제 신호 운영 정보는 사용하지 않습니다.

- `?test=paint&car=tucson&rearview`에서 색을 바꾸며 테일게이트를 확인할 수 있습니다.
- `?test=paint&parkview`는 G타워 부근 상공에서 수로 방향을 바라보는 원경 확인용입니다.
- `?test=paint&signalview`는 신호등 점등 점검용입니다.

### 차량 외장 원본 비교

| 차량 | 원본 Meshy GLB 삼각형 | 기존 외장 | 개선 외장 | 운전석 측 표본의 최근접 정점 거리 중앙값 |
|---|---:|---:|---:|---:|
| 투싼 | 2,557,834 | 88,965 | 250,589 | 24.8 → 18.1 mm |
| GV80 | 4,290,170 | 123,080 | 309,984 | 17.5 → 14.3 mm |
| 일렉트라 E7 | 6,358,520 | 92,723 | 333,974 | 20.0 → 14.3 mm |

외장 파일은 차체, 운전석 문, 유리 두 조각과 복제 전 휠 한 개를 합산했습니다. 원본과 게임 모델의 부품 구성이 다릅니다. 원본을 미터로 정렬한 뒤 x < −0.82, 0.61 < y < 1.09, |z| < 0.88 구간에서 다섯 정점마다 하나씩 골라 차체와 문 메시의 최근접 정점까지 거리를 측정했습니다. 정점 밀도 비교용이며 실제 차체와의 오차나 표면 간 거리와는 다릅니다.

웹 외장 색상 맵은 최대 4096, 노멀맵은 최대 2048로 가져옵니다. 컨벤시아와 주변 건물은 지도와 사진을 참조한 근사 모델입니다. `?test=paint&hallview`로 전시장 외관을, `?test=paint&car=tucson&frontview`로 투싼의 전면부를 확인할 수 있습니다.

### Meshy 원본 외관과 주행

웹에서 도보로 차량 중심 6m 이내에 접근해 약 1.3초 동안 바라보면 한 대씩 원본 외장을 불러옵니다. G로 이 기능을 끄거나 켭니다. 화면의 △ 표시는 로딩이 완료된 실제 삼각형 수입니다. 최초 접속에 모든 파일을 다운로드하지 않습니다. 투싼 2,557,834개, GV80 4,290,170개, E7 6,358,520개의 원본 면을 유지합니다. 위치는 차량 치수에 맞춘 float32이며 노멀과 UV는 16비트로 저장합니다. 원본 창과 실내가 일체형이므로 외부 주행 시점에서도 전체 면을 네 휠과 차체로 분류해 렌더링합니다. 탑승, 도어 개폐와 운전석 시점에는 위 표의 관절이 분리된 모델을 사용합니다.

Originals의 gzip 파일은 별도 Content-Encoding 없이 정적 파일로 배포할 수 있습니다. Scan1~3.txt 첫 행은 총 면 수, 이후 각 행은 청크 파일명입니다. 각 청크는 리틀엔디언 정점과 면 수(uint32 두 개), 위치(float32×3), 법선(int16×3), UV(uint16×2), 인덱스(uint16×3)의 순서로 여러 메시를 담습니다. 검증은 python3 verify-originals.py 로 실행합니다.

Sites 배포 시 `python3 coast/package-web.py coast-site/dist --sites`로 256 MiB 제한에 맞춥니다. GV80 외장 청크만 GitHub의 고정 커밋에서 받고 SHA-256을 검증합니다. 일반 패키지는 모든 데이터를 로컬에 둡니다.

### 송도 지형 및 상가

`Assets/Resources/Relief.txt`는 Copernicus GLO-30 N37 E126 표면 고도를 도로 주행용으로 평활화한 상대 높이입니다. 40m 간격, 81×71, 원점 (-1600,-1000), 작은 엔디언 int16 밀리미터입니다. 건물과 수면 오차를 줄이고 컨벤시아 출발 구역을 평탄화한 근사값입니다. 실제 도로 측량이나 내비게이션에는 사용할 수 없습니다.

`Frontages.txt`는 OpenStreetMap의 건물과 점포를 게임 외벽에 투영한 파생 자료입니다. 필드는 x, z, 외벽 법선 x·z, 폭, 간판 높이, 간판 인덱스 순서입니다. 개별 간판 그래픽, 실제 출입문 방향, 인도 폭과 턱 높이는 시뮬레이션용 가정입니다. 도로 가장자리의 15cm 턱은 보도 끝에서 9mm로 낮아집니다. 보행 및 차량 접지 계산은 동일한 경사 구간을 사용합니다. 시험 화면은 `?test=paint&shopsview` 및 `?test=paint&martview`에서 볼 수 있습니다. 지도와 지형의 출처 및 라이선스는 Player/credits.txt에 있습니다.


### 송도 남부 확인

- [현대프리미엄아울렛 앞](https://santafe-coast-drive.pbw9403.chatgpt.site/?test=paint&outletview)과 [송도바이오대로](https://santafe-coast-drive.pbw9403.chatgpt.site/?test=paint&bioview)에서 시작할 수 있습니다.
- 테스트용 주소에 `?test=drive&car=e7&route=south` 또는 `?test=drive&car=e7&route=southbio`를 붙이면 승차 후 해당 도로에서 7초 가속하고 제동합니다.
- 아울렛 안뜰은 OSM 관계 10147599의 안쪽 윤곽을 반영했습니다. 건물의 높이와 외장재, 가로수, 도로 시설물은 공개 지도와 거리 사진을 바탕으로 재구성한 근사치입니다. 사업장 내부는 구현 범위에서 제외했습니다.
