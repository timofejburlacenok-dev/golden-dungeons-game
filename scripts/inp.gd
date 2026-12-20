class_name Inp
extends RefCounted
## Опрос клавиатуры и мыши по физическим клавишам (работает при любой раскладке).

const KEYS := [KEY_W, KEY_A, KEY_S, KEY_D, KEY_UP, KEY_DOWN, KEY_LEFT, KEY_RIGHT, KEY_SPACE, KEY_SHIFT,
	KEY_Q, KEY_E, KEY_ESCAPE, KEY_P, KEY_TAB, KEY_M, KEY_1, KEY_2, KEY_3]

static var _now := {}
static var _prev := {}

# Автопилот для автоматической проверки игры (--autotest).
static var bot_active := false
static var bot_keys := {}
static var bot_move := Vector3.ZERO
static var bot_aim := Vector3.ZERO


static func update() -> void:
	_prev = _now
	_now = {}
	if bot_active:
		_now = bot_keys.duplicate()
		return
	for k in KEYS:
		_now[k] = Input.is_physical_key_pressed(k)
	_now["lmb"] = Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT)
	_now["rmb"] = Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT)


static func held(k) -> bool:
	return bool(_now.get(k, false))


static func down(k) -> bool:
	return bool(_now.get(k, false)) and not bool(_prev.get(k, false))


static func move() -> Vector2:
	var v := Vector2.ZERO
	if held(KEY_W) or held(KEY_UP): v.y += 1.0
	if held(KEY_S) or held(KEY_DOWN): v.y -= 1.0
	if held(KEY_D) or held(KEY_RIGHT): v.x += 1.0
	if held(KEY_A) or held(KEY_LEFT): v.x -= 1.0
	return v.limit_length(1.0)


static func attack_held() -> bool: return held("lmb")
static func aim_held() -> bool: return held("rmb")
static func dodge_down() -> bool: return down(KEY_SPACE) or down(KEY_SHIFT)
static func potion_down() -> bool: return down(KEY_Q)
static func interact_down() -> bool: return down(KEY_E)
static func pause_down() -> bool: return down(KEY_ESCAPE) or down(KEY_P)
static func map_held() -> bool: return held(KEY_TAB) or held(KEY_M)


static func artifact_down(i: int) -> bool:
	if i == 0: return down(KEY_1)
	if i == 1: return down(KEY_2)
	return down(KEY_3)
