# Santa Fe Coast

[웹에서 플레이](https://santafe-coast-drive.pbw9403.chatgpt.site) · [에셋 출처와 이용 조건](Player/credits.txt)

해안도로를 걸으며 차량을 둘러보고, 운전석 문을 열어 탑승하는 Unity 시뮬레이터입니다. 현대자동차의 공식 제품이 아닙니다. 차량 형상과 주행 동작은 시각적 체험을 위한 근사치입니다.

![해안도로의 차량](Player/coast.jpg)

## 조작

PC에서 키보드와 마우스를 사용하세요. 마우스를 드래그해 둘러보고 왼쪽 앞문 옆에서 E를 누르면 운전석에 앉습니다.

| 키 | 동작 |
| --- | --- |
| W A S D | 보행, 전진·후진, 좌우 조향 |
| Shift | 달리기 |
| E | 운전석 승차, 정차 후 하차 |
| Space | 제동 |
| C | 운전석, 외관 회전, 추적 카메라 전환 |
| 드래그 / 휠 | 시선 이동 / 외관 회전 모드에서 확대 |
| F | 운전석 정면 보기 |
| 1~9 / 0 | 색상 변경 / 기본 모델 |
| R | 차량과 보행 위치 초기화 |

## 실행 및 빌드

Unity Hub에서 Unity 6000.7.0f1과 Web Build Support를 설치합니다. 저장소 루트를 Unity 프로젝트로 열고 Assets/Coast.unity에서 재생합니다. 시뮬레이터는 기본 렌더 파이프라인을 사용합니다.

macOS에서 편집기를 닫은 뒤 다음 명령을 실행합니다. 다른 설치 경로는 UNITY 환경 변수에 지정합니다.

```sh
python3 -m venv ../coast-tools
source ../coast-tools/bin/activate
python3 -m pip install numpy==2.0.2 meshoptimizer==0.2.30a0
bash build-web.sh
python3 package-web.py
python3 -m http.server 8080 --directory dist
```

http://localhost:8080 에서 시작하기를 선택합니다. WebGL 2와 DecompressionStream을 지원하는 최신 데스크톱 브라우저가 필요합니다. 정적 호스팅에는 dist 전체를 업로드하세요. 파일을 직접 열면 로딩되지 않습니다.

## 구성

- Assets/Drive.cs에서 주행, 보행, 승하차와 카메라를 제어합니다.
- Assets/Resources/Car.bytes에 차량 메시와 실내 형상이 들어 있습니다. 실내는 Blender 기반이며 별도 Meshy 실내 모델은 포함되지 않습니다.
- Assets/Resources의 셰이더가 차체 도장, 유리, 가죽, 노면과 바다를 표현합니다.
- Player에 웹 UI와 로더, package-web.py에 배포 파일 분할 및 목록 생성 과정이 있습니다.

## 라이선스

직접 작성한 프로그램 코드는 [MIT](LICENSE)입니다. Meshy 기반 외관에는 CC BY 4.0, Poly Haven 환경 텍스처에는 CC0가 적용됩니다. [출처와 변경 내역](Player/credits.txt)을 함께 보존하세요. 상표와 차량 디자인에 대한 권리는 각 권리자에게 있습니다.

### 웹 성능과 주행 테스트

웹 빌드는 원본 차량의 UV와 텍스처를 유지하면서 삼각형을 약 124만 개에서 29만 개로 줄입니다. 빌드 종료 시 원본 Car.bytes를 복원합니다. 운전석에서는 바퀴를 생략하고 유리 렌더링에는 창문 높이의 삼각형만 사용합니다. 원거리 지형과 수목을 간소화하고 실시간 반사 프로브와 동적 그림자를 끕니다. 노면 셰이더의 접지 그림자는 유지합니다. 첫 화면이 준비될 때까지 로딩 단계가 표시됩니다.

테스트할 때 주소 끝에 `?test=drive`를 붙인 뒤 시작하기를 누르세요. 보행 이동, 운전석 승차, 가속 및 조향, 제동을 자동으로 수행합니다. 상단에 표시되는 drive 다음 값은 카메라 모드(2는 운전석), 이동 거리(m), 순간 속도(m/s), 가속 중 프레임 수입니다. 제동을 마치면 stopped와 남은 속도가 표시됩니다. 일반 주소에서는 자동 운전이 실행되지 않습니다.
