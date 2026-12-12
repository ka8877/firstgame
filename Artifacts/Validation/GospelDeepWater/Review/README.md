# 예수님의 길 · 깊은 데로

[여정 사진첩](GALLERY.md) · [게임 열기](https://ka8877.github.io/firstgame/games/path-of-dawn/) · [이전 Unity 여정 열기](https://ka8877.github.io/firstgame/games/path-of-dawn/classic.html)

## 새 여정

시작 화면에서 **여정 시작**을 누르면 나사렛에서 걷기 시작합니다. V를 누르거나 시점 버튼을 눌러 인물의 뒤에서 보는 시점과 주인공의 눈높이에서 바라보는 시점을 오갈 수 있습니다.

[첫 화면](title.jpeg) · [나사렛에서 걷기](play.jpeg) · [시점 전환](view.jpeg) · [지도](map.jpeg) · [성경과 여정](journal.jpeg) · [모바일 가로 화면](mobile.jpeg)

## 실행 검사

Chromium에서 키보드와 마우스를 쓴 경우와 844×390 모바일 화면에 터치 이벤트를 보낸 경우를 나누어 확인했습니다. 여정을 시작하고 걸은 뒤 시점을 바꾸고 지도, 성경, 설정을 열어 봤습니다. 저장하고 새로 고침한 뒤 같은 위치에서 다시 시작되는지도 확인했습니다. 두 환경 모두 브라우저가 받은 파일을 게임 원본의 SHA-256과 대조했습니다. 실제 휴대전화의 성능은 측정하지 않았습니다.

기존 Unity 게임은 원래 위치와 같은 디렉터리의 `classic.html`에서 열립니다. 포털에서 이전판 링크로 들어가 원래 빌드 파일 네 개가 로드되고 [이전 여정의 시작 화면](classic.jpeg)이 표시되는 것을 확인했습니다.

[입력 및 브라우저 검사 기록](validation.json)에는 각 PNG 화면의 검증값과 이 폴더에 보관한 JPEG 사본의 검증값이 들어 있습니다. [조작법과 사용 자료](../../../../Games/PathOfDawnFirstPerson/README.md)
