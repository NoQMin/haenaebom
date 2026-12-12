// API 응답 타입 (명세 4절). 서버가 주는 그대로.

// ---------- 메뉴 ----------
export type OptionValue = { label: string; adj: string; price?: number }; // price: 추가 금액(원), 없으면 0
export type OptionDef = {
  label: string; // "온도"
  question?: string;
  default?: string; // 있으면 처음부터 선택됨 (예: sweetness=normal)
  values: Record<string, OptionValue>;
};
export type MenuItem = {
  id: string;
  name: string;
  category: string;
  price: number;
  description: string;
  allergens: string[];
  caffeine: boolean;
  options: Record<string, string[]>; // 이 메뉴에서 고를 수 있는 값
  unit?: string; // 세는 단위. 없으면 '잔' (디저트는 '개')
};
// categories·category는 키(한국어 그대로, data-demo에 쓰임). 화면에 보여 줄 이름은 category_labels
export type Menu = {
  categories: string[];
  category_labels?: Record<string, string>;
  option_defs: Record<string, OptionDef>;
  items: MenuItem[];
};

// ---------- 장바구니 ----------
export type DineOption = 'dine_in' | 'takeout';
export type PaymentMethod = 'card' | 'qr';
export type CartLine = { menu_id: string; quantity: number; options: Record<string, string> };
export type Cart = { items: CartLine[]; dine_option: DineOption | null };

// ---------- 미션 ----------
export type Mission = {
  id: string;
  level: 1 | 2 | 3;
  title: string;
  instruction: string;
  goal: {
    items: (CartLine & { name: string })[];
    dine_option: DineOption | null;
    points?: boolean | null; // true: 적립해야 함, false: 적립하지 않아야 함, null·없음: 상관없음
    payment_method?: PaymentMethod | null; // null·없음: 상관없음
  };
};

// ---------- 시범 ----------
export type DemoStep = {
  screen: 'dine' | 'menu' | 'option' | 'cart' | 'confirm' | 'points' | 'pay';
  action: 'tap';
  target: string; // data-demo 이름 (13절)
  say: string; // 자막 + 음성
};
export type Demo = { focus_step: number | null; steps: DemoStep[] };

// ---------- 연습 ----------
export type EventScreen = 'menu' | 'option' | 'cart' | 'confirm';
export type EventContext = {
  category: string | null;
  open_menu_id: string | null;
  sheet_options: Record<string, string> | null;
  sheet_quantity: number | null;
};
export type Intervention = {
  mistake: {
    type: 'extra_item' | 'wrong_option' | 'over_quantity' | 'under_quantity' | 'missing_item';
    menu_id: string | null;
    message: string;
  };
  action_id: string;
  say: string;
  demo: Demo;
  after_demo: string;
  expected_target: string;
  restore: true;
  source: 'ollama' | 'rule';
  ai_ok: boolean;
};
export type HintResult = {
  kind: 'hint' | 'answer';
  level: 1 | 2 | 3 | null;
  text: string;
  highlight_target: string | null;
  demo: Demo | null;
  source: 'ollama' | 'rule';
  ai_ok: boolean;
};
export type Mistake = {
  type: 'wrong_menu' | 'missing_item' | 'extra_item' | 'wrong_quantity' | 'wrong_option' | 'wrong_dine_option' | 'wrong_points' | 'wrong_payment';
  menu_id: string | null;
  expected: string | null;
  actual: string | null;
  message: string;
};
export type Summary = {
  practice_id: string;
  mission_id: string;
  passed: boolean;
  attempts: number;
  hints_used: number;
  interventions: number;
  elapsed_seconds: number | null;
  practice_order_number: string | null;
};
export type SubmitResult = {
  passed: boolean;
  attempt_no: number;
  message: string;
  mistakes: Mistake[];
  demo: Demo | null;
  practice_order_number: string | null;
  next_mission_id: string | null;
  summary: Summary;
};

// ---------- 요청 ----------
export type PracticeStartResponse = { practice_id: string; assist: boolean; mission: Mission };
export type TapEventRequest = {
  type: 'tap';
  target: string;
  screen: EventScreen;
  cart: Cart;
  context: EventContext;
};
export type HintRequest = { screen: EventScreen; cart: Cart; context: EventContext; question: string | null };
export type SubmitRequest = {
  cart: Cart;
  elapsed_seconds: number;
  points_saved: boolean | null; // 적립 화면에서 적립했으면 true, 건너뛰었으면 false
  payment_method: PaymentMethod | null;
};
