class_name Player
extends Actor
## Герой: движение, серия ударов, лук, кувырок, артефакты, зелье, снаряжение, опыт.

static var I: Player

const POTION_MAX := 18.0
const DODGE_MAX := 0.9
const DODGE_TIME := 0.32
const ART_MAX := [9.0, 22.0, 11.0]
const ART_NAMES := ["Солнечный взрыв", "Тотем исцеления", "Веер стрел"]
const MODEL_Y := 0.85
const LAYER := 2
const MASK := 5 # стены (1) + враги (4)

var weapon: Loot.WeaponData
var armor_data: Loot.ArmorData
var level := 1
var gold := 0
var arrows := 24
var kills := 0
var xp := 0.0
var potion_cd := 0.0
var art_cd := [0.0, 0.0, 0.0]
var dodge_cd := 0.0
var prompt := ""
var prompt_color := Color.WHITE
var charge := 0.0
var charging := false
var move_vel := Vector3.ZERO

var leg_l: Node3D
var leg_r: Node3D
var arm_l: Node3D
var arm_r: Node3D
var weapon_pivot: Node3D
var bow: Node3D
var reticle: MeshInstance3D
var armor_parts: Array[MeshInstance3D] = []

var attack_timer := 0.0
var swing_t := 0.0
var swing_dur := 0.2
var combo_window := 0.0
var combo := 0
var swinging := false
var hit_done := false
var no_arrow_warned := false
var swing_from := Quaternion.IDENTITY
var swing_to := Quaternion.IDENTITY
var idle_rot := Quaternion.from_euler(Vector3(deg_to_rad(55), deg_to_rad(-15), 0))
var dodge_t := 0.0
var dodge_dir := Vector3.FORWARD
var face := Vector3.FORWARD
var walk_phase := 0.0


func xp_to_next() -> float: return 40.0 + level * 35.0
func power() -> float: return 1.0 + 0.08 * (level - 1)
func calc_max_hp() -> float: return 100.0 + armor_data.hp + 12.0 * (level - 1)
func move_speed() -> float: return 6.0 * (1.0 + armor_data.speed)


static func create(pos: Vector3) -> Player:
	var p := Player.new()
	p.name = "Player"
	p.process_mode = Node.PROCESS_MODE_PAUSABLE
	Game.I.add_child(p)
	p.global_position = pos
	p._init_player()
	return p


func _init_player() -> void:
	I = self
	team = Combat.PLAYER
	setup_body(0.4, 1.7, LAYER, MASK)
	hit_radius = 0.45
	weapon = Loot.starter_weapon()
	armor_data = Loot.starter_armor()
	max_hp = calc_max_hp()
	hp = max_hp
	armor = armor_data.reduction
	damaged.connect(_on_damaged)
	died.connect(_on_died)
	_build_model()


func _exit_tree() -> void:
	if I == self:
		I = null


func _build_model() -> void:
	model = Art.pivot(self, Vector3(0, MODEL_Y, 0), "Model")
	var o := -MODEL_Y
	var skin := Art.mat(Color(0.95, 0.76, 0.6))
	var dark := Art.mat(Color(0.22, 0.18, 0.16))
	var gold := Art.mat(Art.GOLD, 0.85, 0.35, 0.25)
	var cape := Art.mat(Color(0.62, 0.1, 0.12))
	var am := Loot.armor_material(armor_data)

	leg_l = Art.pivot(model, Vector3(-0.15, 0.5 + o, 0), "LegL")
	Art.box(leg_l, Vector3(0, -0.25, 0), Vector3(0.22, 0.5, 0.24), dark)
	leg_r = Art.pivot(model, Vector3(0.15, 0.5 + o, 0), "LegR")
	Art.box(leg_r, Vector3(0, -0.25, 0), Vector3(0.22, 0.5, 0.24), dark)

	armor_parts.append(Art.box(model, Vector3(0, 0.82 + o, 0), Vector3(0.6, 0.62, 0.36), am))
	Art.box(model, Vector3(0, 0.55 + o, 0), Vector3(0.63, 0.1, 0.38), gold)
	Art.box(model, Vector3(0, 0.85 + o, 0.22), Vector3(0.56, 0.8, 0.05), cape)

	Art.box(model, Vector3(0, 1.36 + o, 0), Vector3(0.42, 0.42, 0.42), skin)
	Art.box(model, Vector3(-0.1, 1.38 + o, -0.215), Vector3(0.07, 0.07, 0.02), dark)
	Art.box(model, Vector3(0.1, 1.38 + o, -0.215), Vector3(0.07, 0.07, 0.02), dark)
	Art.box(model, Vector3(0, 1.56 + o, 0), Vector3(0.48, 0.16, 0.48), gold)
	Art.box(model, Vector3(0, 1.42 + o, 0.08), Vector3(0.48, 0.3, 0.34), gold)
	Art.box(model, Vector3(0, 1.7 + o, 0.02), Vector3(0.08, 0.16, 0.4), cape)

	arm_l = Art.pivot(model, Vector3(-0.4, 1.08 + o, 0), "ArmL")
	armor_parts.append(Art.box(arm_l, Vector3(0, -0.24, 0), Vector3(0.18, 0.5, 0.2), am))
	Art.box(arm_l, Vector3(0, -0.52, 0), Vector3(0.16, 0.12, 0.16), skin)
	arm_r = Art.pivot(model, Vector3(0.4, 1.08 + o, 0), "ArmR")
	armor_parts.append(Art.box(arm_r, Vector3(0, -0.24, 0), Vector3(0.18, 0.5, 0.2), am))
	Art.box(arm_r, Vector3(0, -0.52, 0), Vector3(0.16, 0.12, 0.16), skin)
	Art.box(model, Vector3(-0.42, 1.13 + o, 0), Vector3(0.28, 0.14, 0.3), gold)
	Art.box(model, Vector3(0.42, 1.13 + o, 0), Vector3(0.28, 0.14, 0.3), gold)

	weapon_pivot = Art.pivot(model, Vector3(0.45, 0.6 + o, -0.15), "Weapon")
	weapon_pivot.quaternion = idle_rot
	Loot.build_weapon(weapon_pivot, weapon.kind, weapon.rarity)

	bow = Art.pivot(model, Vector3(-0.3, 0.95 + o, -0.45), "Bow")
	var wood := Art.mat(Color(0.45, 0.28, 0.12))
	Art.box(bow, Vector3.ZERO, Vector3(0.06, 0.6, 0.06), wood)
	Art.box(bow, Vector3(0, 0.42, 0.08), Vector3(0.06, 0.3, 0.06), wood, Vector3(-30, 0, 0))
	Art.box(bow, Vector3(0, -0.42, 0.08), Vector3(0.06, 0.3, 0.06), wood, Vector3(30, 0, 0))
	Art.box(bow, Vector3(0, 0, 0.2), Vector3(0.015, 1.1, 0.015), Art.mat(Color.WHITE))
	bow.visible = false

	Art.cyl(self, Vector3(0, 0.04, 0), Vector3(0.9, 0.005, 0.9), Art.unlit(Color(0, 0, 0, 0.35)))
	Art.light(self, Vector3(0, 3.5, 0), Color(1, 0.85, 0.65), 12.0, 1.4)
	reticle = Art.cyl(self, Vector3.ZERO, Vector3(0.6, 0.005, 0.6), Art.unlit(Color(1, 0.8, 0.3, 0.45)))
	reticle.top_level = true
	cache_meshes()


func _physics_process(delta: float) -> void:
	var g := Game.I
	var active := g != null and g.state == Game.State.PLAYING and not dead
	reticle.visible = active
	if not active:
		return
	attack_timer -= delta
	combo_window -= delta
	dodge_cd -= delta
	potion_cd -= delta
	for i in 3:
		art_cd[i] -= delta

	# Прицел и направление движения относительно камеры.
	var aim_dir := face
	var move := Vector3.ZERO
	var aim_point = null
	var cam := CameraRig.I
	if Inp.bot_active:
		aim_point = Inp.bot_aim
		move = Inp.bot_move.limit_length(1.0)
	elif cam != null:
		var mp := get_viewport().get_mouse_position()
		aim_point = Plane(Vector3.UP, 0.9).intersects_ray(cam.project_ray_origin(mp), cam.project_ray_normal(mp))
		var inp := Inp.move()
		var f := -cam.global_basis.z
		f.y = 0.0
		var r := cam.global_basis.x
		r.y = 0.0
		move = (r.normalized() * inp.x + f.normalized() * inp.y).limit_length(1.0)
	if aim_point != null:
		var ap: Vector3 = aim_point
		var d := ap - global_position
		d.y = 0.0
		if d.length_squared() > 0.01:
			aim_dir = d.normalized()
		reticle.global_position = Vector3(ap.x, 0.065, ap.z)

	if dodge_t > 0.0:
		_dodge_update(delta)
		return
	if Inp.dodge_down() and dodge_cd <= 0.0:
		_start_dodge(move.normalized() if move.length_squared() > 0.01 else face)
		return

	# Лук: держать ПКМ — натягивать, отпустить — выстрел.
	if Inp.aim_held() and not swinging:
		if arrows > 0:
			charging = true
			charge = minf(1.0, charge + delta * 1.4)
			face = aim_dir
		elif not no_arrow_warned:
			no_arrow_warned = true
			Hud.popup(global_position + Vector3.UP * 2.4, "Нет стрел!", Color(1, 0.5, 0.4), 0.9)
	else:
		if charging:
			_fire_arrow(aim_dir)
		charging = false
		charge = 0.0
		no_arrow_warned = false
	bow.visible = charging

	if Inp.attack_held() and not charging and attack_timer <= 0.0:
		_start_swing(aim_dir)
	if swinging:
		_swing_update(delta)
	else:
		weapon_pivot.quaternion = weapon_pivot.quaternion.slerp(idle_rot, 1.0 - exp(-12.0 * delta))

	for i in 3:
		if Inp.artifact_down(i):
			_use_artifact(i, aim_dir)
	if Inp.potion_down():
		_drink_potion()
	_interactions()

	var spd := move_speed() * (0.55 if swinging else 1.0) * (0.45 if charging else 1.0)
	move_vel = move * spd
	motor(move_vel, delta)
	if charging:
		face = aim_dir
	elif not swinging and move.length_squared() > 0.01:
		face = move.normalized()
	rotation.y = lerp_angle(rotation.y, Art.yaw_of(face), 1.0 - exp(-20.0 * delta))
	_animate(move.length(), delta)


# ---------- Кувырок ----------

func _start_dodge(dir: Vector3) -> void:
	dodge_dir = dir
	dodge_t = DODGE_TIME
	dodge_cd = DODGE_MAX
	invulnerable = true
	swinging = false
	charging = false
	charge = 0.0
	bow.visible = false
	face = dir
	rotation.y = Art.yaw_of(dir)
	collision_layer = 0
	collision_mask = 1
	Sfx.play("dodge", 0.8)
	Fx.burst(global_position + Vector3.UP * 0.2, Color(0.6, 0.55, 0.5), 5, 2.5, 0.12)


func _dodge_update(delta: float) -> void:
	dodge_t -= delta
	var k := 1.0 - clampf(dodge_t / DODGE_TIME, 0.0, 1.0)
	motor(dodge_dir * 15.0 * (1.0 - 0.5 * k), delta)
	model.rotation.x = -TAU * k
	if dodge_t <= 0.0:
		model.rotation.x = 0.0
		invulnerable = false
		collision_layer = LAYER
		collision_mask = MASK


# ---------- Ближний бой ----------

func _start_swing(dir: Vector3) -> void:
	face = dir
	rotation.y = Art.yaw_of(dir)
	combo = (combo + 1) % 3 if combo_window > 0.0 else 0
	var interval := weapon.interval * (1.25 if combo == 2 else 1.0)
	attack_timer = interval
	combo_window = interval + 0.45
	swing_dur = clampf(weapon.interval * 0.7, 0.12, 0.3)
	swing_t = 0.0
	swinging = true
	hit_done = false
	if combo == 0:
		swing_from = _q(-5, 85)
		swing_to = _q(-5, -75)
	elif combo == 1:
		swing_from = _q(-5, -85)
		swing_to = _q(-5, 75)
	else:
		swing_from = _q(80, 0)
		swing_to = _q(-50, 0)
	weapon_pivot.quaternion = swing_from
	Sfx.play("swing", 0.7, 0.15)
	knock += dir * 3.0


func _q(x_deg: float, y_deg: float) -> Quaternion:
	return Quaternion.from_euler(Vector3(deg_to_rad(x_deg), deg_to_rad(y_deg), 0))


func _swing_update(delta: float) -> void:
	swing_t += delta
	var k := clampf(swing_t / swing_dur, 0.0, 1.0)
	var e := 1.0 - (1.0 - k) * (1.0 - k)
	weapon_pivot.quaternion = swing_from.slerp(swing_to, e)
	if not hit_done and k >= 0.35:
		hit_done = true
		_melee_hit()
	if k >= 1.0:
		swinging = false


func _melee_hit() -> void:
	var mult := 1.6 if combo == 2 else 1.0
	var dmg := weapon.dmg() * power() * mult
	var crit := randf() < 0.07 + weapon.crit
	if crit:
		dmg *= 2.0
	var c := global_position + face * 0.3
	var steal := weapon.lifesteal
	var on_hit := func(h):
		if steal > 0.0 and h.team == Combat.ENEMY:
			heal(dmg * steal, false)
	var hits := Combat.hit(c, weapon.reach, dmg, Combat.PLAYER, weapon.knock * mult * (1.4 if crit else 1.0), face, weapon.arc, crit, on_hit)
	Fx.slash(c + Vector3.UP * 0.8, face, weapon.reach, weapon.arc, Art.GOLD if combo == 2 else Loot.rarity_color(weapon.rarity))
	if hits > 0:
		Sfx.play("hit", 0.8)
		CameraRig.shake(0.18 if crit else 0.08)


func _fire_arrow(dir: Vector3) -> void:
	if arrows <= 0 or charge < 0.12:
		return
	arrows -= 1
	var full := charge >= 0.98
	var dmg := (7.0 + 16.0 * charge) * power() * (1.0 + 0.12 * (Game.I.floor_num - 1))
	Projectile.spawn(global_position + Vector3.UP * 1.1 + dir * 0.6, dir, 20.0 + 14.0 * charge, dmg, Combat.PLAYER,
		Art.GOLD if full else Color(0.85, 0.8, 0.7), true, full, 4.0)
	Sfx.play("bow")
	face = dir


# ---------- Артефакты и зелье ----------

func _use_artifact(i: int, aim_dir: Vector3) -> void:
	if art_cd[i] > 0.0:
		return
	art_cd[i] = ART_MAX[i]
	var p := global_position
	match i:
		0:
			Combat.hit(p, 5.0, weapon.dmg() * power() * 2.2 + 10.0, Combat.PLAYER, 14.0)
			Fx.ring(p, 5.5, Art.GOLD, 0.45)
			Fx.burst(p + Vector3.UP, Art.GOLD, 24, 9.0, 0.18, 3.0)
			CameraRig.shake(0.3)
			Sfx.play("boom")
		1:
			WorldObjects.heal_totem(p + aim_dir * 1.2)
			Sfx.play("magic")
		2:
			var dmg := 10.0 * power() * (1.0 + 0.12 * (Game.I.floor_num - 1))
			for k in range(-3, 4):
				var dir := aim_dir.rotated(Vector3.UP, deg_to_rad(k * 9.0))
				Projectile.spawn(p + Vector3.UP * 1.1 + dir * 0.6, dir, 26.0, dmg, Combat.PLAYER, Art.GOLD, true, false, 5.0)
			Sfx.play("bow")


func _drink_potion() -> void:
	if potion_cd > 0.0:
		return
	if hp >= max_hp - 0.5:
		Hud.popup(global_position + Vector3.UP * 2.4, "Здоровье полное", Color(0.8, 0.8, 0.8), 0.8)
		return
	potion_cd = POTION_MAX
	heal(max_hp * 0.5)
	Fx.burst(global_position + Vector3.UP, Color(0.4, 1, 0.4), 14, 4.0, 0.12, 1.5)
	Sfx.play("magic", 0.8)


# ---------- Взаимодействие ----------

func _interactions() -> void:
	prompt = ""
	var p := global_position
	var gear: GearPickup = null
	var best := 1.7
	for g in get_tree().get_nodes_in_group("gear"):
		var d := Combat.flat_dist(p, g.global_position)
		if d < best:
			best = d
			gear = g
	var chest: Chest = null
	var best_c := 2.3
	for c in get_tree().get_nodes_in_group("chest"):
		if c.opened:
			continue
		var d := Combat.flat_dist(p, c.global_position)
		if d < best_c:
			best_c = d
			chest = c
	var shrine := WorldObjects.Shrine.current
	if shrine != null and (not is_instance_valid(shrine) or Combat.flat_dist(p, shrine.global_position) > 2.6):
		shrine = null

	if gear != null:
		prompt = _gear_prompt(gear)
		prompt_color = Loot.rarity_color(gear.rarity())
		if Inp.interact_down():
			_equip(gear)
	elif chest != null:
		prompt = "[E] Открыть золотой сундук" if chest.golden else "[E] Открыть сундук"
		prompt_color = Art.GOLD
		if Inp.interact_down():
			chest.open()
	elif shrine != null:
		prompt = "[E] Алтарь заточки: +10%% урона оружию — %d золота" % WorldObjects.Shrine.cost(self)
		prompt_color = Art.GOLD
		if Inp.interact_down():
			shrine.use(self)


func _gear_prompt(g: GearPickup) -> String:
	if g.weapon != null:
		var w := g.weapon
		var extra := " · вампиризм" if w.lifesteal > 0.0 else ""
		return "[E] Взять: %s (%s)\nУрон %d (сейчас %d) · ударов/с %.1f (сейчас %.1f) · дальность %.1f%s" % [
			w.title(), Loot.rarity_name(w.rarity), roundi(w.dmg() * power()), roundi(weapon.dmg() * power()),
			1.0 / w.interval, 1.0 / weapon.interval, w.reach, extra]
	var a := g.armor
	var spd := " · скорость +%d%%" % roundi(a.speed * 100.0) if a.speed > 0.0 else ""
	return "[E] Надеть: %s (%s)\nЗдоровье +%d (сейчас +%d) · защита %d%% (сейчас %d%%)%s" % [
		a.title, Loot.rarity_name(a.rarity), roundi(a.hp), roundi(armor_data.hp),
		roundi(a.reduction * 100.0), roundi(armor_data.reduction * 100.0), spd]


func _equip(g: GearPickup) -> void:
	var at := g.global_position
	var col := Loot.rarity_color(g.rarity())
	g.remove_from_group("gear")
	g.queue_free()
	if g.weapon != null:
		var old := weapon
		weapon = g.weapon
		GearPickup.spawn(at, old, null)
		for child in weapon_pivot.get_children():
			child.queue_free()
		Loot.build_weapon(weapon_pivot, weapon.kind, weapon.rarity)
	else:
		var old_a := armor_data
		armor_data = g.armor
		GearPickup.spawn(at, null, old_a)
		var frac := hp / max_hp
		max_hp = calc_max_hp()
		hp = maxf(1.0, max_hp * frac)
		armor = armor_data.reduction
		var m := Loot.armor_material(armor_data)
		for mi in armor_parts:
			mi.material_override = m
	Sfx.play("equip")
	Hud.popup(global_position + Vector3.UP * 2.4, "Экипировано!", col, 1.0)
	call_deferred("cache_meshes")


# ---------- Опыт ----------

func add_xp(amount: float) -> void:
	xp += amount
	while xp >= xp_to_next():
		xp -= xp_to_next()
		level += 1
		max_hp = calc_max_hp()
		hp = max_hp
		Hud.popup(global_position + Vector3.UP * 2.8, "Уровень %d!" % level, Art.GOLD, 1.6)
		Sfx.play("level")
		Fx.burst(global_position + Vector3.UP, Art.GOLD, 20, 5.0, 0.14, 2.0)
		Fx.ring(global_position, 3.0, Art.GOLD, 0.6)


# ---------- Анимация и события ----------

func _animate(amt: float, delta: float) -> void:
	walk_phase += delta * amt * 11.0
	var s := deg_to_rad(sin(walk_phase) * 40.0 * clampf(amt * 1.5, 0.0, 1.0))
	leg_l.rotation.x = s
	leg_r.rotation.x = -s
	arm_l.rotation.x = deg_to_rad(85.0) if charging else -s * 0.8
	arm_r.rotation.x = deg_to_rad(70.0) if swinging else s * 0.8
	model.position.y = MODEL_Y + absf(sin(walk_phase)) * 0.06 * amt


func _on_damaged(_amount: float, _source: Vector3) -> void:
	Sfx.play("hurt", 0.8)
	CameraRig.shake(0.15)
	invuln_until = now() + 0.25


func _on_died() -> void:
	Sfx.play("death")
	Fx.burst(global_position + Vector3.UP, Color(0.7, 0.1, 0.1), 18, 5.0, 0.15)
	model.rotation.x = deg_to_rad(90)
	model.position.y = 0.25
	charging = false
	bow.visible = false
	Game.I.on_player_died()
