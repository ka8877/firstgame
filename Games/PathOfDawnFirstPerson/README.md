# 예수님의 길 · 깊은 데로

나사렛에서 가족에게 인사를 건네고 요단강을 지나 갈릴리로 향합니다. 어부 시몬과 함께 배를 타고 그물을 내리는 장면은 누가복음 5장 1–11절에서 출발했습니다. 인물의 일상 대화와 이동 경로는 게임을 위해 각색했습니다.

[첫 번째 장 플레이](https://ka8877.github.io/firstgame/games/path-of-dawn/) · [기존 Unity 여정](https://ka8877.github.io/firstgame/games/path-of-dawn/classic.html)

## 실행

Git LFS에서 그림 파일을 받은 뒤 이 디렉터리에서 다음 명령을 실행하면 됩니다.

```sh
python -m http.server 8000 --bind 127.0.0.1 --directory Web
```

브라우저에서 [로컬 플레이](http://127.0.0.1:8000/)를 엽니다. WebGL 2를 지원하는 최신 브라우저를 권장합니다. 이전 여정으로 가는 설정 메뉴의 링크는 Unity 게임과 함께 배포한 공개판에서 동작합니다.

## 조작

| 동작 | PC |
| --- | --- |
| 이동과 시선 돌리기 | WASD로 걷고 마우스를 드래그합니다. |
| 대화와 행동 | E를 누르거나 목표 표시를 클릭합니다. |
| 시점 바꾸기 | V |
| 지도 | M |
| 성경과 여정 | J |
| 설정 | Esc |

처음에는 주인공의 뒤에서 길을 바라봅니다. 시점을 바꾸면 주인공의 눈높이에서 걸을 수 있습니다. 새 장의 저장 키는 `galilee.deep.v1`입니다. 이전 Unity 여정은 자체 브라우저 저장 공간을 사용합니다.

터치 화면에서는 왼쪽 조이스틱으로 걷고, 화면을 드래그해 주위를 둘러봅니다. 오른쪽 위에서 시점과 성경, 설정을 열 수 있습니다.

## 소스 살펴보기

**라헬에게 빵을 나눠 주면 그물 당기기가 왜 쉬워질까요?** 갈릴리에서 한나를 만난 뒤 지도를 열고 파란 표식의 **주변 이야기**를 선택해 보세요. 다음 순서로 코드를 읽으면 작은 선택이 다른 장면까지 이어지는 과정을 볼 수 있습니다.

1. [journey.js](Web/journey.js)의 `steps`가 다음 목적지를 정합니다. 지도에서 장소나 주변 이야기를 고르면 `goTo`가 이동 경로를 찾고, 도착하면 `interact`가 대화를 엽니다. 라헬과 빵을 나눈 기록은 `state.notes`에 남습니다.
2. 같은 파일의 `embark`에서 그물을 당기는 판정 범위 `margin`을 확인하세요. 처음에는 금빛 구간의 중심에서 좌우로 각각 0.18씩 허용합니다. 라헬이 준 아마실이 있으면 0.25로 넓어집니다. 타이밍을 세 번 맞추면 그물이 올라옵니다.
3. [fishing.js](Web/fishing.js)의 `makeVoyage`와 `draw`가 배와 그물의 움직임을 그립니다. `pulls` 값이 바뀔 때 수면 위의 그물이 어떻게 달라지는지 살펴보세요.

장면을 만드는 코드는 따로 읽을 수 있습니다.

- [pilgrim.js](Web/pilgrim.js)의 `buildPilgrim`은 뒤에서 보며 걸을 수 있는 3D 주인공을 만들고, `update`는 속도에 맞춰 걸음걸이를 바꿉니다. 마을 사람들과 대화 장면의 인물은 입체 배경에 배치한 자체 제작 2D 삽화입니다.
- [land.js](Web/land.js)와 [river.js](Web/river.js)에서 지형과 강변을 만들고 걷지 못하는 구역을 지정합니다.
- [lake.css](Web/lake.css)는 미니맵, 목표, 조이스틱 등 게임 화면에 겹쳐 보이는 조작부(HUD)를 배치합니다. [sound.js](Web/sound.js)는 배경 음악과 물소리 등을 만듭니다. 대화는 글과 삽화로만 진행하며 음성 더빙은 없습니다.

## 브라우저 검사

Python용 Playwright와 Chromium을 설치한 환경에서 로컬 서버를 켜 두고 다음 두 명령을 실행합니다. 결과 디렉터리는 매번 새로 지정합니다.

```sh
python ../../Tools/Web/check-deep-water.py http://127.0.0.1:8000/ desktop /tmp/galilee-desktop
python ../../Tools/Web/check-deep-water.py http://127.0.0.1:8000/ mobile /tmp/galilee-mobile
```

## 그림과 글꼴, 렌더링

- 인물과 배경, 장면의 WebP 원화는 이 장을 위해 OpenAI 이미지 생성 도구로 제작했습니다.
- Lake는 Noto Sans CJK KR Regular 2.004의 부분 글꼴입니다. © 2014-2021 Adobe (http://www.adobe.com/).
- Word는 Noto Serif CJK KR Bold 2.003의 부분 글꼴입니다. © 2017-2024 Adobe (http://www.adobe.com/).
- 두 글꼴은 [SIL Open Font License 1.1](Web/art/OFL.txt)에 따라 배포합니다.
- Three.js r160은 [공식 npm 배포본](https://registry.npmjs.org/three/0.160.0)에서 가져왔습니다. [MIT 사용권](Web/vendor/three.LICENSE.txt)과 [배포 파일의 검증값](three-distribution.json)을 함께 보관합니다.
