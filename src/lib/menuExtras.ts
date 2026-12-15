// 늘어난 메뉴 옵션과 디저트 (backend-requests.md 6·9절). 서버 메뉴에 아직 없는 것을 프론트에서 덧붙인다.
// shortcut: 서버가 새 옵션·디저트를 내려주기 전까지의 임시 덧붙이기. 서버가 반영하면 이 파일과 store의 withMenuExtras 호출을 지운다.
import type { CartLine, Menu, MenuItem, OptionDef } from '../api/types';

const EXTRA_DEFS: Record<string, OptionDef> = {
  size: {
    label: '크기', question: '컵 크기는 어떻게 드릴까요?', default: 'regular',
    values: { regular: { label: '보통 (레귤러)', adj: '' }, large: { label: '크게 (라지)', adj: '', price: 500 } },
  },
  shot: {
    label: '커피 진하기', question: '커피는 보통으로 드릴까요?', default: 'normal',
    values: { light: { label: '연하게', adj: '' }, normal: { label: '보통', adj: '' }, extra: { label: '진하게 (샷 추가)', adj: '', price: 500 } },
  },
  milk: {
    label: '우유', question: '어떤 우유로 드릴까요?', default: 'whole',
    values: { whole: { label: '일반 우유', adj: '' }, lowfat: { label: '저지방 우유', adj: '' }, oat: { label: '오트 우유', adj: '', price: 500 } },
  },
  syrup: {
    label: '시럽', question: '시럽을 넣어 드릴까요?', default: 'none',
    values: { none: { label: '넣지 않음', adj: '' }, vanilla: { label: '바닐라 시럽', adj: '', price: 500 }, hazelnut: { label: '헤이즐넛 시럽', adj: '', price: 500 } },
  },
  warm: {
    label: '데우기', question: '따뜻하게 데워 드릴까요?', default: 'no',
    values: { no: { label: '그대로', adj: '' }, yes: { label: '따뜻하게 데워서', adj: '따뜻하게 데운' } },
  },
  honey: {
    label: '꿀', question: '꿀을 넣어 드릴까요?', default: 'none',
    values: { none: { label: '넣지 않음', adj: '' }, add: { label: '꿀 추가', adj: '', price: 500 } },
  },
};

const DESSERT = '디저트';
const EXTRA_ITEMS: MenuItem[] = [
  { id: 'choco_cookie', name: '초코 쿠키', category: DESSERT, price: 2500, unit: '개', caffeine: false,
    description: '초콜릿 조각이 콕콕 박힌 바삭한 쿠키예요. 데우면 초콜릿이 말랑해져요.', allergens: ['밀', '우유', '달걀'], options: { warm: ['no', 'yes'] } },
  { id: 'croissant', name: '크루아상', category: DESSERT, price: 3500, unit: '개', caffeine: false,
    description: '버터 향이 고소한 겹겹이 빵이에요. 데우면 더 바삭해요.', allergens: ['밀', '우유'], options: { warm: ['no', 'yes'] } },
  { id: 'cheesecake', name: '치즈 케이크', category: DESSERT, price: 4500, unit: '개', caffeine: false,
    description: '부드럽고 진한 치즈 케이크 한 조각이에요. 차갑게만 나와요.', allergens: ['밀', '우유', '달걀'], options: {} },
  { id: 'madeleine', name: '마들렌', category: DESSERT, price: 2000, unit: '개', caffeine: false,
    description: '레몬 향이 살짝 나는 조개 모양 작은 빵이에요.', allergens: ['밀', '우유', '달걀'], options: {} },
];

const COFFEE = ['americano', 'decaf_americano', 'cafe_latte', 'vanilla_latte'];
const MILK = ['cafe_latte', 'vanilla_latte', 'green_tea_latte', 'strawberry_latte'];
const EXTRA_ITEM_OPTIONS: Record<string, string[]> = {
  shot: COFFEE,
  milk: MILK,
  syrup: ['americano', 'decaf_americano', 'cafe_latte'],
  honey: ['chamomile'],
};

/** 서버가 모르는 옵션 이름·메뉴 id (서버로 보낼 때 뺀다) */
export const localOnlyOptions = new Set<string>();
export const localOnlyItems = new Set<string>();

export function withMenuExtras(menu: Menu): Menu {
  localOnlyOptions.clear();
  localOnlyItems.clear();
  const option_defs = { ...menu.option_defs };
  for (const [name, def] of Object.entries(EXTRA_DEFS)) {
    if (option_defs[name]) continue;
    option_defs[name] = def;
    localOnlyOptions.add(name);
  }
  const items = menu.items.map((item) => {
    const options = { ...item.options };
    for (const name of localOnlyOptions) {
      const applies = name === 'size' || EXTRA_ITEM_OPTIONS[name]?.includes(item.id);
      if (applies && !options[name]) options[name] = Object.keys(option_defs[name].values);
    }
    return { ...item, options };
  });
  for (const extra of EXTRA_ITEMS) {
    if (items.some((i) => i.id === extra.id)) continue;
    items.push(extra);
    localOnlyItems.add(extra.id);
  }
  const categories = items.some((i) => i.category === DESSERT) && !menu.categories.includes(DESSERT)
    ? [...menu.categories, DESSERT] : menu.categories;
  return { ...menu, categories, option_defs, items };
}

/** 서버로 보내는 옵션: 서버가 모르는 옵션은 뺀다 */
export function serverOptions(options: Record<string, string>): Record<string, string> {
  return Object.fromEntries(Object.entries(options).filter(([k]) => !localOnlyOptions.has(k)));
}

/** 서버로 보내는 장바구니 줄: 서버가 모르는 메뉴는 빼고, 서버가 모르는 옵션도 뺀다 */
export function serverLines(lines: CartLine[]): CartLine[] {
  return lines.filter((l) => !localOnlyItems.has(l.menu_id)).map((l) => ({ ...l, options: serverOptions(l.options) }));
}

/** 추가 메뉴 권유에 보여 줄 디저트 */
export const dessertsOf = (menu: Menu): MenuItem[] => menu.items.filter((i) => i.category === DESSERT);

/** 디저트를 아직 안 담았으면 '주문하기' 뒤에 디저트 권유 창이 뜬다 */
export const needsUpsell = (menu: Menu, cart: { menu_id: string }[]): boolean => {
  const ds = dessertsOf(menu);
  return ds.length > 0 && !cart.some((l) => ds.some((d) => d.id === l.menu_id));
};
