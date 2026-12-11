// 늘어난 메뉴 옵션 (backend-requests.md 5절). 서버 메뉴에 아직 없는 옵션을 프론트에서 덧붙인다.
// shortcut: 서버가 새 옵션을 내려주기 전까지의 임시 덧붙이기. 서버가 반영하면 이 파일과 store의 withMenuExtras 호출을 지운다.
import type { Menu, OptionDef } from '../api/types';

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
  honey: {
    label: '꿀', question: '꿀을 넣어 드릴까요?', default: 'none',
    values: { none: { label: '넣지 않음', adj: '' }, add: { label: '꿀 추가', adj: '', price: 500 } },
  },
};

const COFFEE = ['americano', 'decaf_americano', 'cafe_latte', 'vanilla_latte'];
const MILK = ['cafe_latte', 'vanilla_latte', 'green_tea_latte', 'strawberry_latte'];
const EXTRA_ITEM_OPTIONS: Record<string, string[]> = {
  shot: COFFEE,
  milk: MILK,
  syrup: ['americano', 'decaf_americano', 'cafe_latte'],
  honey: ['chamomile'],
};

/** 서버가 모르는 옵션 이름 (서버로 보낼 때 뺀다) */
export const localOnlyOptions = new Set<string>();

export function withMenuExtras(menu: Menu): Menu {
  localOnlyOptions.clear();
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
  return { ...menu, option_defs, items };
}

/** 서버로 보내는 옵션: 서버가 모르는 옵션은 뺀다 */
export function serverOptions(options: Record<string, string>): Record<string, string> {
  return Object.fromEntries(Object.entries(options).filter(([k]) => !localOnlyOptions.has(k)));
}
