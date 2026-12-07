# 이미지 넣는 곳

파일을 아래 이름 그대로 넣으면 앱에 바로 나옵니다. 파일이 없으면 지금처럼 이모지가 보입니다.

## 메인 화면 배경 — `background/`

| 파일 | 쓰이는 곳 |
|---|---|
| `background/main.jpg` | 시작(메인) 화면 배경. 세로 이미지 권장 (예: 1080×1920) |

## 메뉴 사진 — `menu/`

파일 이름 = 메뉴 id. **정사각형(1:1), 600×600px 안팎**이면 충분합니다 (메뉴 카드가 정사각형이라 가운데 기준으로 잘립니다). 한 장에 200KB 아래로 맞춰 주세요.

| 파일 | 메뉴 |
|---|---|
| `menu/americano.jpg` | 아메리카노 |
| `menu/decaf_americano.jpg` | 디카페인 아메리카노 |
| `menu/cafe_latte.jpg` | 카페라떼 |
| `menu/vanilla_latte.jpg` | 바닐라라떼 |
| `menu/green_tea_latte.jpg` | 녹차라떼 |
| `menu/strawberry_latte.jpg` | 딸기라떼 |
| `menu/lemonade.jpg` | 레몬에이드 |
| `menu/chamomile.jpg` | 캐모마일 차 |

- 확장자는 `.jpg`만 읽습니다. PNG라면 JPG로 바꿔 저장해 주세요.
- 백엔드에 메뉴가 추가되면 그 메뉴 id로 파일을 하나 더 넣으면 됩니다.
