class_name Hud
extends Control
## Весь интерфейс: титульный экран, полосы здоровья, панель умений, мини-карта,
## всплывающие числа, меню паузы, экраны смерти и победы.

static var I: Hud

const PANEL := Color(0.06, 0.05, 0.04, 0.78)
const EDGE := Color(0.62, 0.43, 0.08, 0.95)

var font: Font
var popups: Array = []
var banner_title := ""
var banner_sub := ""
var banner_t := 0.0
var menu: VBoxContainer
var minimap: MiniMap
var buttons := {}
var _last_state := -1


## Мини-карта в углу: отдельный Control с обрезкой по краям.
class MiniMap extends Control:
	func _draw() -> void:
		var g := Game.I
		draw_rect(Rect2(Vector2.ZERO, size), Color(0.04, 0.035, 0.03, 0.8))
		if g == null or g.minimap_tex == null or Player.I == null:
			return
		var d := g.dungeon
		var pt := Vector2(Player.I.global_position.x, Player.I.global_position.z) / Dungeon.TILE
		var sc := 5.0
		draw_set_transform(size * 0.5, PI / 4.0, Vector2(sc, sc))
		draw_texture(g.minimap_tex, -pt)
		Hud.draw_markers(self, g, d, Vector2.ZERO - pt, 1.0 / sc)
		draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)
		draw_rect(Rect2(Vector2.ZERO, size), Art.DARK_GOLD, false, 2.0)


func _ready() -> void:
	I = self
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	process_mode = Node.PROCESS_MODE_ALWAYS
	font = ThemeDB.fallback_font

	minimap = MiniMap.new()
	minimap.clip_contents = true
	minimap.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(minimap)

	menu = VBoxContainer.new()
	menu.add_theme_constant_override("separation", 14)
	add_child(menu)
	_button("start", "Начать поход", func(): Game.I.start_run())
	_button("resume", "Продолжить", func(): Game.I.resume())
	_button("endless", "Бесконечный режим", func(): Game.I.continue_endless())
	_button("retry", "Начать заново", func(): Game.I.start_run())
	_button("title", "В главное меню", func(): Game.I.go_to_title())
	_button("quit", "Выйти из игры", func(): Game.I.quit())


func _exit_tree() -> void:
	if I == self:
		I = null


func _button(id: String, text: String, cb: Callable) -> void:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(340, 56)
	b.focus_mode = Control.FOCUS_NONE
	b.add_theme_font_size_override("font_size", 24)
	b.add_theme_color_override("font_color", Color(1, 0.9, 0.6))
	b.add_theme_color_override("font_hover_color", Color(1, 1, 0.85))
	for st in ["normal", "hover", "pressed"]:
		var sb := StyleBoxFlat.new()
		sb.bg_color = Color(0.12, 0.09, 0.05, 0.92) if st == "normal" else (Color(0.3, 0.2, 0.06, 0.95) if st == "hover" else Color(0.45, 0.3, 0.05, 0.95))
		sb.border_color = Art.GOLD if st != "normal" else EDGE
		sb.set_border_width_all(2)
		sb.set_corner_radius_all(6)
		b.add_theme_stylebox_override(st, sb)
	b.pressed.connect(func():
		Sfx.play("equip", 0.6)
		cb.call())
	menu.add_child(b)
	buttons[id] = b


static func popup(pos: Vector3, text: String, color: Color, size := 1.0) -> void:
	if I == null:
		return
	if I.popups.size() > 80:
		I.popups.pop_front()
	I.popups.append({"pos": pos, "text": text, "color": color, "size": size, "t": 0.0,
		"dx": randf_range(-14.0, 14.0)})


static func banner(title: String, sub: String) -> void:
	if I == null:
		return
	I.banner_title = title
	I.banner_sub = sub
	I.banner_t = 3.2


func _process(delta: float) -> void:
	position = Vector2.ZERO
	size = get_viewport_rect().size
	var paused := get_tree().paused
	if not paused:
		for p in popups:
			p["t"] += delta
		popups = popups.filter(func(p): return p["t"] < 1.0)
		banner_t = maxf(0.0, banner_t - delta)
	_update_menu()
	queue_redraw()
	if minimap.visible:
		minimap.queue_redraw()


func _update_menu() -> void:
	var g := Game.I
	if g == null:
		return
	var st: int = g.state
	var vs := size
	minimap.size = Vector2(220, 220)
	minimap.position = Vector2(vs.x - 240, 20)
	minimap.visible = st == Game.State.PLAYING and not Inp.map_held()
	if st == _last_state:
		menu.position = Vector2((vs.x - menu.size.x) * 0.5, vs.y * 0.52)
		return
	_last_state = st
	var show := {}
	match st:
		Game.State.TITLE: show = {"start": true, "quit": true}
		Game.State.PAUSED: show = {"resume": true, "title": true}
		Game.State.DEAD: show = {"retry": true, "title": true}
		Game.State.VICTORY: show = {"endless": true, "title": true}
	for id in buttons:
		buttons[id].visible = show.has(id)
	menu.visible = not show.is_empty()
	menu.reset_size()
	menu.position = Vector2((vs.x - menu.size.x) * 0.5, vs.y * 0.52)


# ---------- Рисование ----------

func _txt(x: float, y: float, text: String, fsize: int, col: Color, align := HORIZONTAL_ALIGNMENT_CENTER, outline := 4) -> void:
	var w := font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, fsize).x
	var px := x
	if align == HORIZONTAL_ALIGNMENT_CENTER:
		px = x - w * 0.5
	elif align == HORIZONTAL_ALIGNMENT_RIGHT:
		px = x - w
	if outline > 0:
		draw_string_outline(font, Vector2(px, y), text, HORIZONTAL_ALIGNMENT_LEFT, -1, fsize, outline, Color(0, 0, 0, col.a * 0.85))
	draw_string(font, Vector2(px, y), text, HORIZONTAL_ALIGNMENT_LEFT, -1, fsize, col)


func _panel(r: Rect2, edge := true) -> void:
	draw_rect(r, PANEL)
	if edge:
		draw_rect(r, EDGE, false, 2.0)


func _bar(r: Rect2, frac: float, col: Color, back := Color(0.15, 0.05, 0.05, 0.9)) -> void:
	draw_rect(r, back)
	draw_rect(Rect2(r.position, Vector2(r.size.x * clampf(frac, 0.0, 1.0), r.size.y)), col)
	draw_rect(Rect2(r.position, Vector2(r.size.x * clampf(frac, 0.0, 1.0), r.size.y * 0.35)), Color(1, 1, 1, 0.18))
	draw_rect(r, Color(0, 0, 0, 0.9), false, 2.0)


func _draw() -> void:
	var g := Game.I
	if g == null:
		return
	var vs := size
	match g.state:
		Game.State.TITLE:
			_draw_title(vs)
			return
	_draw_world_ui(g)
	_draw_hud(g, vs)
	if Inp.map_held() and g.state == Game.State.PLAYING:
		_draw_big_map(g, vs)
	if banner_t > 0.0:
		var a := clampf(banner_t, 0.0, 1.0) * clampf((3.2 - banner_t) * 3.0, 0.0, 1.0)
		_txt(vs.x * 0.5, vs.y * 0.24, banner_title, 46, Color(Art.GOLD, a), HORIZONTAL_ALIGNMENT_CENTER, 8)
		if banner_sub != "":
			_txt(vs.x * 0.5, vs.y * 0.24 + 42, banner_sub, 24, Color(1, 0.95, 0.85, a))
	match g.state:
		Game.State.PAUSED:
			draw_rect(Rect2(Vector2.ZERO, vs), Color(0, 0, 0, 0.55))
			_txt(vs.x * 0.5, vs.y * 0.36, "Пауза", 64, Art.GOLD, HORIZONTAL_ALIGNMENT_CENTER, 8)
			_draw_controls(vs.x * 0.5, vs.y * 0.82, 18)
		Game.State.DEAD:
			draw_rect(Rect2(Vector2.ZERO, vs), Color(0.15, 0, 0, 0.6))
			_txt(vs.x * 0.5, vs.y * 0.3, "Вы пали", 72, Color(1, 0.3, 0.25), HORIZONTAL_ALIGNMENT_CENTER, 8)
			_draw_stats(g, vs)
		Game.State.VICTORY:
			draw_rect(Rect2(Vector2.ZERO, vs), Color(0.15, 0.1, 0, 0.55))
			_txt(vs.x * 0.5, vs.y * 0.27, "Золотой Король повержен!", 60, Art.GOLD, HORIZONTAL_ALIGNMENT_CENTER, 8)
			_txt(vs.x * 0.5, vs.y * 0.27 + 46, "Сокровища подземелий принадлежат вам. Но Бездна ждёт…", 24, Color(1, 0.95, 0.85))
			_draw_stats(g, vs)


func _draw_title(vs: Vector2) -> void:
	draw_rect(Rect2(Vector2.ZERO, vs), Color(0, 0, 0, 0.35))
	var t := Time.get_ticks_msec() / 1000.0
	var y := vs.y * 0.27
	_txt(vs.x * 0.5 + 4, y + 5, "GOLDEN DUNGEONS", 96, Color(0.25, 0.12, 0.0, 0.8), HORIZONTAL_ALIGNMENT_CENTER, 0)
	_txt(vs.x * 0.5, y, "GOLDEN DUNGEONS", 96, Art.GOLD.lerp(Color(1, 0.95, 0.6), 0.5 + 0.5 * sin(t * 2.0)), HORIZONTAL_ALIGNMENT_CENTER, 10)
	_txt(vs.x * 0.5, y + 56, "Золотые подземелья", 30, Color(1, 0.92, 0.75))
	_txt(vs.x * 0.5, y + 96, "Спуститесь на 5 этажей и сразите Золотого Короля", 22, Color(0.9, 0.85, 0.75))
	var best: int = Game.I.best_floor
	if best > 0:
		_txt(vs.x * 0.5, y + 130, "Рекорд: этаж %d" % best, 22, Art.GOLD)
	_draw_controls(vs.x * 0.5, vs.y * 0.86, 18)


func _draw_controls(x: float, y: float, fs: int) -> void:
	var c := Color(0.85, 0.82, 0.75, 0.95)
	_txt(x, y, "WASD — движение · ЛКМ — удар (серия из 3) · ПКМ — натянуть лук · Пробел/Shift — кувырок", fs, c)
	_txt(x, y + fs + 10, "1/2/3 — артефакты · Q — зелье · E — взять/открыть · Tab — карта · Esc — пауза", fs, c)


func _draw_stats(g: Game, vs: Vector2) -> void:
	var p := Player.I
	if p == null:
		return
	var y := vs.y * 0.4
	var lines := [
		"Этаж: %d   ·   Уровень героя: %d" % [g.floor_num, p.level],
		"Убито врагов: %d   ·   Золото: %d" % [p.kills, p.gold],
		"Время: %s   ·   Рекорд: этаж %d" % [_time(g.run_time), g.best_floor],
	]
	for i in lines.size():
		_txt(vs.x * 0.5, y + i * 32, lines[i], 24, Color(1, 0.95, 0.85))


func _time(t: float) -> String:
	var s := int(t)
	return "%d:%02d" % [s / 60, s % 60]


func _project(p: Vector3) -> Variant:
	var cam := CameraRig.I
	if cam == null or cam.is_position_behind(p):
		return null
	return cam.unproject_position(p)


func _draw_world_ui(g: Game) -> void:
	# Полоски здоровья врагов.
	for e in g.enemies:
		if not is_instance_valid(e) or e.dead or e.is_boss or e.hp >= e.max_hp:
			continue
		var sp = _project(e.global_position + Vector3.UP * (e.body_height + 0.5))
		if sp == null:
			continue
		var w := 54.0 if e.kind != Enemy.Kind.BRUTE else 80.0
		_bar(Rect2(sp - Vector2(w * 0.5, 4), Vector2(w, 7)), e.hp / e.max_hp, Color(0.9, 0.2, 0.15), Color(0.1, 0.02, 0.02, 0.85))
	# Натяжение лука.
	var p := Player.I
	if p != null and p.charging:
		var sp2 = _project(p.global_position + Vector3.UP * 2.4)
		if sp2 != null:
			var full := p.charge >= 0.98
			_bar(Rect2(sp2 - Vector2(40, 4), Vector2(80, 8)), p.charge, Art.GOLD if full else Color(0.9, 0.85, 0.7), Color(0, 0, 0, 0.7))
	# Всплывающие числа.
	for pp in popups:
		var k: float = pp["t"]
		var sp3 = _project(pp["pos"] + Vector3.UP * k * 1.3)
		if sp3 == null:
			continue
		var c: Color = pp["color"]
		c.a = clampf((1.0 - k) * 2.5, 0.0, 1.0)
		var fs := int(24.0 * float(pp["size"]) * (1.0 + 0.4 * maxf(0.0, 0.15 - k) / 0.15))
		var pos: Vector2 = sp3
		_txt(pos.x + pp["dx"] * k, pos.y, pp["text"], fs, c)


func _draw_hud(g: Game, vs: Vector2) -> void:
	var p := Player.I
	if p == null:
		return
	# Слева сверху: этаж, золото, задача.
	_panel(Rect2(16, 16, 380, 118))
	_txt(30, 46, "Этаж %d · %s" % [g.floor_num, LevelBuilder.floor_name(g.floor_num)], 20, Art.GOLD, HORIZONTAL_ALIGNMENT_LEFT, 3)
	_coin(Vector2(38, 70))
	_txt(54, 78, str(p.gold), 22, Color(1, 0.9, 0.5), HORIZONTAL_ALIGNMENT_LEFT, 3)
	_txt(150, 78, "Стрелы: %d" % p.arrows, 20, Color(0.9, 0.88, 0.8), HORIZONTAL_ALIGNMENT_LEFT, 3)
	_txt(290, 78, _time(g.run_time), 20, Color(0.8, 0.78, 0.72), HORIZONTAL_ALIGNMENT_LEFT, 3)
	var obj := "Найдите и победите хранителя этажа"
	if g.portal_open:
		obj = "Портал открыт — войдите в него"
	elif g.active_boss != null:
		obj = "Победите: " + g.active_boss.display_name
	_txt(30, 112, obj, 17, Color(0.95, 0.92, 0.85), HORIZONTAL_ALIGNMENT_LEFT, 3)

	# Полоса босса.
	var b := g.active_boss
	if b != null and is_instance_valid(b) and not b.dead:
		var bw := minf(720.0, vs.x * 0.5)
		var br := Rect2((vs.x - bw) * 0.5, 40, bw, 22)
		_txt(vs.x * 0.5, 32, b.display_name + (" — ЯРОСТЬ" if b.enraged else ""), 24, Color(1, 0.4, 0.3) if b.enraged else Art.GOLD)
		_bar(br, b.hp / b.max_hp, Color(0.85, 0.12, 0.1) if b.enraged else Color(0.8, 0.55, 0.1))

	# Снизу по центру: здоровье, опыт, умения.
	var cx := vs.x * 0.5
	var by := vs.y - 150.0
	var hw := 440.0
	_bar(Rect2(cx - hw * 0.5, by, hw, 26), p.hp / p.max_hp, Color(0.8, 0.12, 0.12))
	_txt(cx, by + 20, "%d / %d" % [ceili(p.hp), roundi(p.max_hp)], 18, Color.WHITE, HORIZONTAL_ALIGNMENT_CENTER, 3)
	_bar(Rect2(cx - hw * 0.5, by + 32, hw, 8), p.xp / p.xp_to_next(), Color(0.4, 0.9, 0.35), Color(0.05, 0.1, 0.05, 0.9))
	_txt(cx - hw * 0.5 - 12, by + 22, "Ур. %d" % p.level, 22, Art.GOLD, HORIZONTAL_ALIGNMENT_RIGHT, 3)

	var slot := 64.0
	var gap := 10.0
	var n := 5
	var sx := cx - (n * slot + (n - 1) * gap) * 0.5
	var sy := by + 52.0
	for i in 3:
		_slot(Rect2(sx + i * (slot + gap), sy, slot, slot), str(i + 1), p.art_cd[i], Player.ART_MAX[i], i)
	_slot(Rect2(sx + 3 * (slot + gap), sy, slot, slot), "Q", p.potion_cd, Player.POTION_MAX, 3)
	_slot(Rect2(sx + 4 * (slot + gap), sy, slot, slot), "␣", p.dodge_cd, Player.DODGE_MAX, 4)

	# Снизу слева: снаряжение.
	var w := p.weapon
	var a := p.armor_data
	_panel(Rect2(16, vs.y - 112, 400, 96))
	_txt(30, vs.y - 84, w.title(), 20, Loot.rarity_color(w.rarity), HORIZONTAL_ALIGNMENT_LEFT, 3)
	_txt(30, vs.y - 62, "Урон %d · %.1f уд/с%s" % [roundi(w.dmg() * p.power()), 1.0 / w.interval, " · вампиризм" if w.lifesteal > 0.0 else ""], 16, Color(0.9, 0.88, 0.8), HORIZONTAL_ALIGNMENT_LEFT, 3)
	_txt(30, vs.y - 38, a.title, 20, Loot.rarity_color(a.rarity), HORIZONTAL_ALIGNMENT_LEFT, 3)
	_txt(30, vs.y - 18, "Здоровье +%d · защита %d%%" % [roundi(a.hp), roundi(a.reduction * 100.0)], 16, Color(0.9, 0.88, 0.8), HORIZONTAL_ALIGNMENT_LEFT, 3)

	# Подсказка взаимодействия.
	if p.prompt != "":
		var lines := p.prompt.split("\n")
		var py := by - 30.0 - (lines.size() - 1) * 26.0
		for i in lines.size():
			_txt(cx, py + i * 26.0, lines[i], 22 if i == 0 else 17, p.prompt_color if i == 0 else Color(0.95, 0.92, 0.85))

	if g.endless:
		_txt(vs.x - 24, 268, "Бесконечный режим", 18, Color(1, 0.5, 0.4), HORIZONTAL_ALIGNMENT_RIGHT, 3)
	_txt(vs.x - 24, 262 - 6 + (24 if g.endless else 0) + 6, "Tab — карта", 15, Color(0.8, 0.78, 0.7, 0.8), HORIZONTAL_ALIGNMENT_RIGHT, 3)


func _coin(c: Vector2) -> void:
	draw_circle(c, 9.0, Art.DARK_GOLD)
	draw_circle(c, 7.0, Art.GOLD)
	draw_circle(c + Vector2(-2, -2), 2.5, Color(1, 0.95, 0.7))


func _slot(r: Rect2, key: String, cd: float, cd_max: float, icon: int) -> void:
	_panel(r)
	var c := r.get_center()
	match icon:
		0:
			draw_circle(c, 13, Art.GOLD)
			for k in 8:
				var a := k * TAU / 8.0
				draw_line(c + Vector2(cos(a), sin(a)) * 16, c + Vector2(cos(a), sin(a)) * 24, Art.GOLD, 3.0)
		1:
			draw_rect(Rect2(c + Vector2(-5, -10), Vector2(10, 26)), Art.GOLD)
			draw_circle(c + Vector2(0, -15), 8, Color(0.5, 1, 0.5))
		2:
			for k in range(-2, 3):
				var a := deg_to_rad(-90 + k * 16)
				var d := Vector2(cos(a), sin(a))
				draw_line(c + Vector2(0, 16), c + Vector2(0, 16) + d * 32, Color(0.95, 0.9, 0.75), 2.5)
				draw_circle(c + Vector2(0, 16) + d * 32, 3, Art.GOLD)
		3:
			draw_circle(c + Vector2(0, 5), 14, Color(0.85, 0.15, 0.2))
			draw_rect(Rect2(c + Vector2(-5, -18), Vector2(10, 12)), Color(0.8, 0.8, 0.85))
			draw_circle(c + Vector2(-5, 1), 4, Color(1, 0.6, 0.6, 0.7))
		4:
			draw_arc(c, 16, -PI * 0.9, PI * 0.6, 20, Color(0.8, 0.85, 1.0), 4.0)
			draw_line(c + Vector2(14, 10), c + Vector2(22, 2), Color(0.8, 0.85, 1.0), 4.0)
	if cd > 0.0:
		var f := clampf(cd / cd_max, 0.0, 1.0)
		draw_rect(Rect2(r.position.x, r.position.y + r.size.y * (1.0 - f), r.size.x, r.size.y * f), Color(0, 0, 0, 0.65))
		_txt(c.x, c.y + 9, str(ceili(cd)), 24, Color.WHITE)
	_txt(r.position.x + 7, r.position.y + 18, key, 15, Color(1, 0.9, 0.6), HORIZONTAL_ALIGNMENT_LEFT, 3)


func _draw_big_map(g: Game, vs: Vector2) -> void:
	if g.minimap_tex == null:
		return
	draw_rect(Rect2(Vector2.ZERO, vs), Color(0, 0, 0, 0.6))
	var d := g.dungeon
	var sc := minf(vs.x, vs.y) * 0.85 / (float(maxi(d.w, d.h)) * 1.41)
	var half := Vector2(d.w, d.h) * 0.5
	draw_set_transform(vs * 0.5, PI / 4.0, Vector2(sc, sc))
	draw_texture(g.minimap_tex, -half)
	Hud.draw_markers(self, g, d, -half, 1.0 / sc * 1.6)
	draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)
	_txt(vs.x * 0.5, 60, "Карта · этаж %d" % g.floor_num, 34, Art.GOLD)


## Значки на карте (в координатах клеток, с учётом смещения origin).
static func draw_markers(ci: CanvasItem, g: Game, d: Dungeon, origin: Vector2, unit: float) -> void:
	var t := Time.get_ticks_msec() / 1000.0
	if not g.portal_open:
		var bc := Vector2(d.center(d.boss_room)) + Vector2(0.5, 0.5) + origin
		if d.explored[d.idx(d.center(d.boss_room).x, d.center(d.boss_room).y)] == 1:
			ci.draw_circle(bc, 6.0 * unit, Color(1, 0.25, 0.2, 0.9))
	if g.portal_open:
		var pc := Vector2(d.center(d.boss_room)) + Vector2(0.5, 0.5) + origin
		ci.draw_circle(pc, (6.0 + sin(t * 5.0) * 1.5) * unit, Art.GOLD)
	var p := Player.I
	if p != null:
		var pp := Vector2(p.global_position.x, p.global_position.z) / Dungeon.TILE + origin
		var f := Vector2(-sin(p.rotation.y), -cos(p.rotation.y))
		var r := Vector2(-f.y, f.x)
		var pts := PackedVector2Array([pp + f * 9.0 * unit, pp - f * 5.0 * unit + r * 6.0 * unit, pp - f * 5.0 * unit - r * 6.0 * unit])
		ci.draw_colored_polygon(pts, Color(1, 1, 1))
