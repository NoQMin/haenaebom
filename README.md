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

## 배포 (Vercel, 자동)

GitHub 저장소를 Vercel에 연결해 두면, push할 때마다 Vercel이 `vercel.json`대로 테스트 → 빌드 → 배포합니다. 테스트가 실패하면 배포하지 않습니다. 사진을 추가하거나 고친 뒤 push만 하면 1~2분 뒤 반영됩니다.

- 처음 한 번: vercel.com → **Add New → Project** → GitHub 저장소 Import. 이 앱이 저장소의 하위 폴더에 있으면 **Root Directory**를 그 폴더로 지정합니다. 나머지 설정은 `vercel.json`이 정합니다.
- 주소: `https://<프로젝트>.vercel.app` (HashRouter라서 경로 설정은 따로 필요 없음)
- 백엔드 `ALLOWED_ORIGINS`에 위 주소가 있어야 메뉴·미션을 불러옵니다 (백엔드 담당에게 요청). 미리보기 배포(브랜치·PR마다 생기는 주소)는 주소가 매번 달라서, 허용하지 않으면 API를 못 부릅니다.
- 다른 백엔드를 쓰려면 Vercel 프로젝트 **Settings → Environment Variables**에 `VITE_API_BASE`를 넣습니다.

예전 방식(Cloud Run 등 Docker): `docker build -t cafe-kiosk . && docker run -p 8080:8080 cafe-kiosk`

