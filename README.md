# 해내봄 교육용 키오스크 (프론트엔드)

노약자가 카페 키오스크 주문을 연습하는 앱. 명세: `frontend-implementation-spec.md`.

```bash
npm i
npm run dev                                   # http://localhost:5173 (배포 백엔드 사용)
VITE_API_BASE=http://localhost:8000 npm run dev   # 로컬 백엔드
npm test                                      # 단위 테스트 (vitest)
npm run build                                 # tsc --noEmit && vite build
node e2e/run.mjs http://localhost:5173        # 실제 서버로 E2E (크롬 필요, CHROME_PATH로 지정 가능)
```

- `src/lib/` 순수 함수 (reducer·장바구니·시범·연습 규칙) — 모두 vitest
- `src/kiosk/` 화면과 전역 상태(`store.tsx`)
- 메뉴 사진: `public/images/menu/<메뉴 id>.jpg` (자세한 규칙은 `public/images/README.md`)

## 배포 (GitHub Pages, 자동)

`main`에 push하면 `.github/workflows/deploy.yml`이 테스트 → 빌드 → 배포까지 합니다. 사진을 추가하거나 고친 뒤 push만 하면 몇 분 뒤 반영됩니다.

- 주소: `https://<계정>.github.io/<저장소>/`
- 처음 한 번: 저장소 **Settings → Pages → Source**를 **GitHub Actions**로 바꿉니다.
- 백엔드 `ALLOWED_ORIGINS`에 `https://<계정>.github.io`가 있어야 메뉴·미션을 불러옵니다 (백엔드 담당에게 요청).
- 진행 상황은 저장소 **Actions** 탭에서 봅니다. 테스트가 실패하면 배포하지 않습니다.

예전 방식(Cloud Run 등 Docker): `docker build -t cafe-kiosk . && docker run -p 8080:8080 cafe-kiosk`
