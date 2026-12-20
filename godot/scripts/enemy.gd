class_name Enemy
extends Actor
## Враги и боссы. Обычные враги охотятся по полю путей, боссы ходят по циклу атак.

enum Kind { GHOUL, ARCHER, BRUTE, SPARK, GUARDIAN, KING }

const LAYER := 4
const MASK := 7 # стены + герой + другие враги

# hp, dmg, speed, range, cooldown, windup, xp, gold, radius, height, knock_resist
const STATS := {
	Kind.GHOUL: [38.0, 9.0, 3.6, 1.7, 1.1, 0.45, 10, 2, 0.4, 1.6, 0.0],
	Kind.ARCHER: [26.0, 8.0, 3.2, 11.0, 2.2, 0.6, 12, 3, 0.35, 1.7, 0.0],
	Kind.BRUTE: [150.0, 22.0, 2.5, 3.0, 2.6, 1.0, 30, 6, 0.8, 2.4, 0.6],
	Kind.SPARK: [14.0, 20.0, 5.8, 2.2, 1.0, 0.75, 8, 1, 0.35, 1.0, 0.0],
	Kind.GUARDIAN: [700.0, 18.0, 3.0, 3.0, 1.0, 1.0, 150, 30, 1.1, 3.2, 0.9],
	Kind.KING: [1600.0, 20.0, 2.6, 3.0, 1.0, 1.0, 400, 80, 0.9, 3.6, 0.95],
}
const NAMES := {
	Kind.GHOUL: "Упырь", Kind.ARCHER: "Костяной лучник", Kind.BRUTE: "Громила",
	Kind.SPARK: "Искра", Kind.GUARDIAN: "Каменный Страж", Kind.KING: "Золотой Король",
}

var kind := Kind.GHOUL
var display_name := ""
var dmg := 10.0
var speed := 3.0
var attack_range := 1.7
var cooldown := 1.0
var windup := 0.5
var xp_reward := 10
var gold_reward := 2
var is_boss := false
var room_index := -1
var no_reward := false
var floor_num := 1

var alerted := false
var boss_active := false
var enraged := false
var attack_cd := 0.0
var winding := 0.0
var attack_dir := Vector3.FORWARD
var think_t := 0.0
var has_los := false
var strafe := 1.0
var walk_phase := 0.0
var dying := -1.0
var home := Vector3.ZERO

# Очередь действий босса: [пауза_после, Callable]
var seq: Array = []
var seq_wait := 0.0
var channel: Callable
var channel_t := 0.0
var pattern_i := 0

var leg_l: Node3D
var leg_r: Node3D
var arm_l: Node3D
var arm_r: Node3D
var glow: MeshInstance3D


static func spawn(k: int, pos: Vector3, fl: int, parent: Node, room := -1) -> Enemy:
	var e := Enemy.new()
	e.kind = k
	e.floor_num = fl
	e.room_index = room
	var s: Array = STATS[k]
	var hp_mul := 1.0 + 0.4 * (fl - 1)
	var dmg_mul := 1.0 + 0.22 * (fl - 1)
	e.max_hp = s[0] * hp_mul
	e.hp = e.max_hp
	e.dmg = s[1] * dmg_mul
	e.speed = s[2]
	e.attack_range = s[3]
	e.cooldown = s[4]
	e.windup = s[5]
	e.xp_reward = roundi(s[6] * (1.0 + 0.15 * (fl - 1)))
	e.gold_reward = s[7] + fl / 2
	e.knock_resist = s[10]
	e.is_boss = k == Kind.GUARDIAN or k == Kind.KING
	e.display_name = NAMES[k]
	e.team = Combat.ENEMY
	e.add_to_group("enemies")
	parent.add_child(e)
	e.global_position = Vector3(pos.x, 0, pos.z)
	e.home = e.global_position
	e.setup_body(s[8], s[9], LAYER, MASK)
	e.rotation.y = randf() * TAU
	e.attack_cd = randf_range(0.3, 1.0)
	e.strafe = 1.0 if randf() < 0.5 else -1.0
	e._build_model()
	return e


# ---------- Модели ----------

func _build_model() -> void:
	model = Art.pivot(self, Vector3.ZERO, "Model")
	match kind:
		Kind.GHOUL: _model_humanoid(Color(0.45, 0.58, 0.4), Color(0.3, 0.26, 0.22), 1.0, Color(1, 0.3, 0.2))
		Kind.ARCHER: _model_skeleton()
		Kind.BRUTE: _model_humanoid(Color(0.5, 0.42, 0.36), Color(0.28, 0.2, 0.15), 1.45, Color(1, 0.5, 0.1))
		Kind.SPARK: _model_spark()
		Kind.GUARDIAN: _model_guardian()
		Kind.KING: _model_king()
	Art.cyl(self, Vector3(0, 0.04, 0), Vector3(hit_radius * 2.2, 0.005, hit_radius * 2.2), Art.unlit(Color(0, 0, 0, 0.35)))
	cache_meshes()


func _limbs(m: Material, s: float, leg_h: float, arm_y: float, arm_x: float, arm_len: float, arm_w: float) -> void:
	leg_l = Art.pivot(model, Vector3(-0.15 * s, leg_h, 0), "LegL")
	Art.box(leg_l, Vector3(0, -leg_h * 0.5, 0), Vector3(0.22, leg_h, 0.24) * Vector3(s, 1, s), m)
	leg_r = Art.pivot(model, Vector3(0.15 * s, leg_h, 0), "LegR")
	Art.box(leg_r, Vector3(0, -leg_h * 0.5, 0), Vector3(0.22, leg_h, 0.24) * Vector3(s, 1, s), m)
	arm_l = Art.pivot(model, Vector3(-arm_x, arm_y, 0), "ArmL")
	Art.box(arm_l, Vector3(0, -arm_len * 0.5, 0), Vector3(arm_w, arm_len, arm_w), m)
	arm_r = Art.pivot(model, Vector3(arm_x, arm_y, 0), "ArmR")
	Art.box(arm_r, Vector3(0, -arm_len * 0.5, 0), Vector3(arm_w, arm_len, arm_w), m)


func _eyes(y: float, z: float, spread: float, c: Color, size := 0.08) -> void:
	var em := Art.mat(c, 0.0, 0.5, 4.0)
	Art.box(model, Vector3(-spread, y, z), Vector3(size, size * 0.8, 0.03), em)
	Art.box(model, Vector3(spread, y, z), Vector3(size, size * 0.8, 0.03), em)


func _model_humanoid(skin: Color, cloth: Color, s: float, eye: Color) -> void:
	var sm := Art.mat(skin)
	var cm := Art.mat(cloth)
	_limbs(cm, s, 0.5 * s, 1.1 * s, 0.42 * s, 0.75 * s, 0.2 * s)
	for a in [arm_l, arm_r]:
		(a.get_child(0) as MeshInstance3D).material_override = sm
	Art.box(model, Vector3(0, 0.85 * s, 0), Vector3(0.62, 0.7, 0.38) * s, cm)
	Art.box(model, Vector3(0, 1.4 * s, -0.05 * s), Vector3(0.44, 0.42, 0.42) * s, sm)
	_eyes(1.44 * s, -0.27 * s, 0.1 * s, eye)
	if kind == Kind.BRUTE:
		Art.box(model, Vector3(0, 1.15 * s, 0), Vector3(0.95, 0.25, 0.5) * s, Art.mat(Color(0.35, 0.35, 0.38), 0.7, 0.5))
		Art.box(arm_r, Vector3(0, -0.85 * s, -0.1), Vector3(0.35, 0.5, 0.35) * s, Art.mat(Color(0.3, 0.22, 0.15)))
		Art.box(model, Vector3(-0.17 * s, 1.68 * s, 0), Vector3(0.08, 0.2, 0.08) * s, Art.mat(Color(0.9, 0.85, 0.75)), Vector3(0, 0, 20))
		Art.box(model, Vector3(0.17 * s, 1.68 * s, 0), Vector3(0.08, 0.2, 0.08) * s, Art.mat(Color(0.9, 0.85, 0.75)), Vector3(0, 0, -20))


func _model_skeleton() -> void:
	var bone := Art.mat(Color(0.86, 0.84, 0.76))
	_limbs(bone, 0.6, 0.55, 1.15, 0.33, 0.6, 0.1)
	Art.box(model, Vector3(0, 0.9, 0), Vector3(0.4, 0.55, 0.2), bone)
	for i in 3:
		Art.box(model, Vector3(0, 0.75 + i * 0.13, -0.11), Vector3(0.44, 0.05, 0.04), Art.mat(Color(0.6, 0.58, 0.5)))
	Art.box(model, Vector3(0, 1.42, 0), Vector3(0.38, 0.38, 0.38), bone)
	Art.box(model, Vector3(0, 1.55, 0.05), Vector3(0.44, 0.2, 0.44), Art.mat(Color(0.25, 0.2, 0.35)))
	_eyes(1.44, -0.2, 0.09, Color(0.4, 0.8, 1.0))
	var bow := Art.pivot(arm_l, Vector3(0, -0.55, -0.1), "Bow")
	var wood := Art.mat(Color(0.35, 0.22, 0.1))
	Art.box(bow, Vector3.ZERO, Vector3(0.05, 0.9, 0.05), wood)
	Art.box(bow, Vector3(0, 0, 0.15), Vector3(0.01, 0.9, 0.01), Art.mat(Color.WHITE))


func _model_spark() -> void:
	var core := Art.mat(Color(1, 0.45, 0.1), 0.0, 0.4, 3.0)
	glow = Art.ball(model, Vector3(0, 0.6, 0), Vector3.ONE * 0.6, core)
	Art.ball(model, Vector3(0, 0.6, 0), Vector3.ONE * 0.35, Art.mat(Color(1, 0.95, 0.6), 0.0, 0.3, 5.0))
	var dark := Art.mat(Color(0.2, 0.12, 0.08))
	for i in 6:
		var a := i * TAU / 6.0
		Art.box(model, Vector3(cos(a) * 0.3, 0.6, sin(a) * 0.3), Vector3.ONE * 0.16, dark, Vector3(45, rad_to_deg(a), 45))
	Art.light(model, Vector3(0, 0.6, 0), Color(1, 0.5, 0.2), 4.0, 1.2)


func _model_guardian() -> void:
	var stone := Art.mat(Color(0.42, 0.4, 0.38), 0.0, 0.95)
	var moss := Art.mat(Color(0.3, 0.42, 0.25))
	_limbs(stone, 2.2, 1.0, 2.5, 1.1, 1.6, 0.5)
	Art.box(model, Vector3(0, 1.8, 0), Vector3(1.6, 1.5, 1.0), stone)
	Art.box(model, Vector3(0, 2.4, 0.1), Vector3(1.7, 0.35, 1.1), moss)
	Art.box(model, Vector3(0, 2.95, -0.1), Vector3(0.8, 0.7, 0.75), stone)
	_eyes(3.0, -0.48, 0.18, Color(0.4, 1.0, 0.9), 0.14)
	glow = Art.box(model, Vector3(0, 1.8, -0.51), Vector3(0.4, 0.4, 0.05), Art.mat(Color(0.4, 1, 0.9), 0.0, 0.4, 4.0))
	Art.box(arm_l, Vector3(0, -1.7, 0), Vector3(0.75, 0.7, 0.75), stone)
	Art.box(arm_r, Vector3(0, -1.7, 0), Vector3(0.75, 0.7, 0.75), stone)
	Art.light(model, Vector3(0, 2.2, -1.2), Color(0.4, 1, 0.9), 7.0, 1.5)


func _model_king() -> void:
	var gold := Art.mat(Art.GOLD, 0.9, 0.3, 0.3)
	var robe := Art.mat(Color(0.45, 0.05, 0.1))
	var dark := Art.mat(Color(0.12, 0.1, 0.1))
	_limbs(dark, 1.4, 0.8, 2.6, 0.75, 1.2, 0.3)
	Art.box(model, Vector3(0, 1.2, 0), Vector3(1.3, 1.6, 0.9), robe)
	Art.box(model, Vector3(0, 2.2, 0), Vector3(1.2, 0.9, 0.75), gold)
	Art.box(model, Vector3(0, 2.6, 0), Vector3(1.6, 0.3, 0.9), gold)
	Art.box(model, Vector3(0, 3.05, -0.05), Vector3(0.6, 0.6, 0.6), Art.mat(Color(0.85, 0.8, 0.7)))
	_eyes(3.08, -0.36, 0.13, Color(1, 0.85, 0.2), 0.12)
	for i in 5:
		var x := -0.28 + i * 0.14
		Art.box(model, Vector3(x, 3.48, 0), Vector3(0.1, 0.3 if i % 2 == 0 else 0.2, 0.62), gold)
	Art.box(model, Vector3(0, 3.36, 0), Vector3(0.66, 0.12, 0.66), gold)
	var staff := Art.pivot(arm_r, Vector3(0, -1.2, -0.1), "Staff")
	Art.box(staff, Vector3(0, 0.3, 0), Vector3(0.1, 2.6, 0.1), gold)
	glow = Art.ball(staff, Vector3(0, 1.7, 0), Vector3.ONE * 0.4, Art.mat(Color(1, 0.8, 0.3), 0.0, 0.3, 5.0))
	Art.box(model, Vector3(0, 1.4, 0.48), Vector3(1.2, 2.2, 0.06), robe)
	Art.light(model, Vector3(0, 3.0, -1.0), Color(1, 0.8, 0.4), 8.0, 1.6)


# ---------- Поведение ----------

func alert() -> void:
	if alerted or dead:
		return
	alerted = true
	if is_boss:
		return
	for e in Game.I.enemies:
		if e != self and not e.alerted and not e.is_boss and Combat.flat_dist(e.global_position, global_position) < 9.0:
			e.alerted = true


func activate_boss() -> void:
	if boss_active or dead:
		return
	boss_active = true
	alerted = true
	attack_cd = 1.2
	Sfx.play("boom", 0.8)
	CameraRig.shake(0.3)
	Fx.ring(global_position, 6.0, Color(1, 0.3, 0.2), 0.6)


func take_damage(amount: float, source: Vector3, knockback := 0.0, crit := false) -> bool:
	if is_boss and not boss_active:
		activate_boss()
	var ok := super.take_damage(amount, source, knockback, crit)
	if ok:
		alert()
		if not is_boss and winding <= 0.0:
			attack_cd = maxf(attack_cd, 0.15)
	return ok


func _physics_process(delta: float) -> void:
	if dying >= 0.0:
		dying += delta
		var k := clampf(dying / 0.35, 0.0, 1.0)
		model.scale = Vector3.ONE * maxf(0.01, 1.0 - k)
		if k >= 1.0:
			queue_free()
		return
	var g := Game.I
	var p := Player.I
	if g == null or g.state != Game.State.PLAYING or p == null:
		return
	attack_cd -= delta
	think_t -= delta
	var to_p := p.global_position - global_position
	to_p.y = 0.0
	var dist := to_p.length()
	if think_t <= 0.0:
		think_t = randf_range(0.15, 0.3)
		has_los = dist < 18.0 and g.dungeon.line_of_sight(global_position, p.global_position, 0.2)
		if not alerted and not is_boss and not p.dead and has_los and dist < 10.0:
			alert()
	if p.dead:
		_idle(delta)
		return
	if is_boss:
		if boss_active:
			_boss_update(delta, p, to_p, dist)
		else:
			_animate(0.0, delta)
		return
	if not alerted:
		_idle(delta)
		return
	if winding > 0.0:
		winding -= delta
		motor(Vector3.ZERO, delta)
		_face(attack_dir if kind != Kind.ARCHER else to_p.normalized(), delta, 6.0)
		_windup_pose(1.0 - winding / windup)
		if winding <= 0.0:
			_release(p, to_p, dist)
		return
	match kind:
		Kind.ARCHER:
			_archer(delta, p, to_p, dist)
		_:
			_melee_chase(delta, p, to_p, dist)


func _idle(delta: float) -> void:
	motor(Vector3.ZERO, delta)
	_animate(0.0, delta)


func _chase_dir(p: Player, to_p: Vector3) -> Vector3:
	if has_los:
		return to_p.normalized()
	var d := Game.I.dungeon.flow_direction(global_position)
	return d if d != Vector3.ZERO else to_p.normalized()


func _melee_chase(delta: float, p: Player, to_p: Vector3, dist: float) -> void:
	var reach := attack_range + p.hit_radius
	if dist <= reach * 0.9 and attack_cd <= 0.0 and has_los:
		_start_windup(to_p.normalized())
		return
	var move := Vector3.ZERO
	if dist > reach * 0.75:
		move = _chase_dir(p, to_p) * speed
	motor(move, delta)
	_face(to_p.normalized() if dist < 4.0 else (move.normalized() if move != Vector3.ZERO else to_p.normalized()), delta, 10.0)
	_animate(move.length() / maxf(speed, 0.01), delta)


func _archer(delta: float, p: Player, to_p: Vector3, dist: float) -> void:
	var dir := to_p.normalized()
	var move := Vector3.ZERO
	if not has_los or dist > attack_range:
		move = _chase_dir(p, to_p) * speed
	elif dist < 5.0:
		var back := -dir
		var probe := global_position + back * 1.2
		if Game.I.dungeon.is_walk_world(probe):
			move = back * speed * 0.9
		else:
			move = dir.cross(Vector3.UP) * strafe * speed * 0.8
	else:
		move = dir.cross(Vector3.UP) * strafe * speed * 0.35
		if randf() < delta * 0.4:
			strafe = -strafe
		if attack_cd <= 0.0:
			_start_windup(dir)
			return
	motor(move, delta)
	_face(dir if has_los and dist < attack_range + 2.0 else move.normalized(), delta, 10.0)
	_animate(move.length() / maxf(speed, 0.01), delta)


func _start_windup(dir: Vector3) -> void:
	attack_dir = dir
	winding = windup
	match kind:
		Kind.BRUTE:
			var at := global_position + dir * 1.6
			Fx.telegraph(at, attack_range, windup, Callable(), self)
		Kind.SPARK:
			Fx.telegraph(global_position, attack_range + 0.4, windup, Callable(), self)
			Sfx.play("zap", 0.6)


func _release(p: Player, to_p: Vector3, dist: float) -> void:
	attack_cd = cooldown * randf_range(0.85, 1.2)
	match kind:
		Kind.GHOUL:
			Combat.hit(global_position + attack_dir * 0.3, attack_range, dmg, Combat.ENEMY, 5.0, attack_dir, 110.0)
			Fx.slash(global_position + Vector3.UP * 0.9 + attack_dir * 0.3, attack_dir, attack_range, 110.0, Color(1, 0.4, 0.3))
			Sfx.play("swing", 0.5, 0.2)
		Kind.ARCHER:
			var target := p.global_position
			var tof := dist / 16.0
			target += p.move_vel * tof * 0.7
			var d := target - global_position
			d.y = 0.0
			Projectile.spawn(global_position + Vector3.UP * 1.2 + d.normalized() * 0.5, d.normalized(), 16.0, dmg, Combat.ENEMY, Color(0.85, 0.85, 0.95), true)
			Sfx.play("bow", 0.6)
		Kind.BRUTE:
			var at := global_position + attack_dir * 1.6
			Combat.hit(at, attack_range, dmg, Combat.ENEMY, 12.0)
			Fx.ring(at, attack_range, Color(1, 0.6, 0.3), 0.35)
			Fx.burst(at, Color(0.5, 0.45, 0.4), 12, 6.0, 0.2)
			CameraRig.shake(0.2)
			Sfx.play("boom", 0.7)
		Kind.SPARK:
			Combat.hit(global_position, attack_range + 0.4, dmg, Combat.ENEMY, 10.0)
			Fx.burst(global_position + Vector3.UP * 0.6, Color(1, 0.6, 0.2), 22, 8.0, 0.16, 3.0)
			Fx.ring(global_position, attack_range + 0.4, Color(1, 0.6, 0.2), 0.3)
			Sfx.play("boom", 0.6)
			CameraRig.shake(0.15)
			no_reward = false
			xp_reward = roundi(xp_reward * 0.5)
			gold_reward = 0
			kill()


func _windup_pose(k: float) -> void:
	if arm_l == null:
		if glow != null:
			glow.scale = Vector3.ONE * (0.6 + 0.25 * sin(k * 30.0))
		return
	var a := deg_to_rad(-150.0 * clampf(k * 1.5, 0.0, 1.0))
	if kind == Kind.ARCHER:
		arm_l.rotation.x = deg_to_rad(-90)
		arm_r.rotation.x = deg_to_rad(-90) + k * 0.4
	else:
		arm_l.rotation.x = a
		arm_r.rotation.x = a


func _face(dir: Vector3, delta: float, rate: float) -> void:
	if dir.length_squared() < 0.001:
		return
	rotation.y = lerp_angle(rotation.y, Art.yaw_of(dir), 1.0 - exp(-rate * delta))


func _animate(amt: float, delta: float) -> void:
	walk_phase += delta * (3.0 + amt * 9.0)
	if kind == Kind.SPARK:
		model.position.y = 0.15 + sin(walk_phase * 1.5) * 0.12
		model.rotation.y += delta * 4.0
		return
	if leg_l == null:
		return
	var s := deg_to_rad(sin(walk_phase) * 35.0 * clampf(amt, 0.0, 1.0))
	leg_l.rotation.x = s
	leg_r.rotation.x = -s
	if kind == Kind.ARCHER:
		arm_l.rotation.x = deg_to_rad(-60)
		arm_r.rotation.x = -s * 0.6
	elif kind == Kind.GHOUL:
		arm_l.rotation.x = deg_to_rad(-80) + s * 0.3
		arm_r.rotation.x = deg_to_rad(-80) - s * 0.3
	else:
		arm_l.rotation.x = -s * 0.7
		arm_r.rotation.x = s * 0.7
	model.position.y = absf(sin(walk_phase)) * 0.05 * amt


# ---------- Боссы ----------

func _boss_update(delta: float, p: Player, to_p: Vector3, dist: float) -> void:
	if not enraged and hp < max_hp * 0.5:
		enraged = true
		speed *= 1.3
		Hud.banner(display_name + " в ярости!", "")
		Fx.burst(global_position + Vector3.UP * 2.0, Color(1, 0.2, 0.1), 30, 8.0, 0.25, 2.0)
		Sfx.play("boom")
		CameraRig.shake(0.4)
	if glow != null and kind == Kind.KING:
		glow.scale = Vector3.ONE * (1.0 + 0.2 * sin(now() * 6.0)) * (1.6 if enraged else 1.0)
	# Канал (непрерывное действие, например вращение).
	if channel.is_valid():
		channel_t -= delta
		channel.call(delta)
		if channel_t <= 0.0:
			channel = Callable()
			arm_l.rotation.z = 0.0
			arm_r.rotation.z = 0.0
		return
	if seq_wait > 0.0:
		seq_wait -= delta
		motor(Vector3.ZERO, delta)
		_face(to_p.normalized(), delta, 4.0)
		_animate(0.0, delta)
		return
	if not seq.is_empty():
		var step: Array = seq.pop_front()
		seq_wait = float(step[0])
		var fn: Callable = step[1]
		fn.call()
		return
	# Между атаками — сближение.
	var move := Vector3.ZERO
	if dist > 3.0:
		move = _chase_dir(p, to_p) * speed
	motor(move, delta)
	_face(to_p.normalized(), delta, 6.0)
	_animate(move.length() / speed, delta)
	if attack_cd <= 0.0:
		_next_pattern(p)


func _rage() -> float:
	return 0.7 if enraged else 1.0


func _next_pattern(p: Player) -> void:
	var r := _rage()
	if kind == Kind.GUARDIAN:
		match pattern_i % 4:
			0, 2: _guardian_slam(p, r)
			1: _guardian_spin(r)
			3: _summon([Kind.GHOUL, Kind.GHOUL, Kind.SPARK] if enraged else [Kind.GHOUL, Kind.GHOUL])
		attack_cd = 1.6 * r
	else:
		match pattern_i % 6:
			0, 1: _king_radial(r)
			2, 3: _king_chain(p, r)
			4: _king_teleport()
			5: _summon([Kind.SPARK, Kind.SPARK, Kind.GHOUL, Kind.ARCHER] if enraged else [Kind.SPARK, Kind.GHOUL, Kind.ARCHER])
		attack_cd = 1.3 * r
	pattern_i += 1


func _guardian_slam(p: Player, r: float) -> void:
	var count := 2 if enraged else 1
	for i in count:
		seq.append([0.75 * r, func():
			if not is_instance_valid(p) or p.dead:
				return
			var at := p.global_position
			arm_l.rotation.x = deg_to_rad(-160)
			arm_r.rotation.x = deg_to_rad(-160)
			var boom := func():
				Combat.hit(at, 3.2, dmg * 1.2, Combat.ENEMY, 14.0)
				Fx.ring(at, 3.2, Color(0.6, 1, 0.9), 0.4)
				Fx.burst(at, Color(0.5, 0.48, 0.45), 18, 7.0, 0.25)
				CameraRig.shake(0.3)
				Sfx.play("boom", 0.8)
			Fx.telegraph(at, 3.2, 1.0 * r, boom, self)
		])
	seq.append([0.6, func(): pass])


func _guardian_spin(r: float) -> void:
	seq.append([0.0, func():
		Sfx.play("swing", 1.0)
		arm_l.rotation = Vector3(0, 0, deg_to_rad(-90))
		arm_r.rotation = Vector3(0, 0, deg_to_rad(90))
		var tick := [0.0]
		channel_t = 2.4 / r
		channel = func(dt: float):
			var pl := Player.I
			var dir := Vector3.ZERO
			if pl != null:
				dir = pl.global_position - global_position
				dir.y = 0.0
				dir = dir.normalized()
			motor(dir * speed * 1.25, dt)
			model.rotation.y += dt * 14.0
			tick[0] -= dt
			if tick[0] <= 0.0:
				tick[0] = 0.3
				Combat.hit(global_position, 3.0, dmg * 0.6, Combat.ENEMY, 9.0)
				Fx.ring(global_position, 3.0, Color(0.6, 1, 0.9), 0.2)
				Sfx.play("swing", 0.5, 0.25)
			if channel_t <= dt:
				model.rotation.y = 0.0
	])
	seq.append([0.9, func(): pass])


func _summon(kinds: Array) -> void:
	seq.append([1.2, func():
		Sfx.play("magic")
		Fx.ring(global_position, 4.0, Color(0.8, 0.3, 1.0), 0.6)
		var d := Game.I.dungeon
		for k in kinds:
			for attempt in 8:
				var a := randf() * TAU
				var pos := global_position + Vector3(cos(a), 0, sin(a)) * randf_range(2.5, 5.0)
				if d.is_walk_world(pos) and d.room_at(pos) == room_index:
					var e := Enemy.spawn(k, pos, floor_num, Game.I.level_root, room_index)
					e.no_reward = true
					e.alerted = true
					e.attack_cd = 1.0
					Fx.burst(pos + Vector3.UP, Color(0.8, 0.3, 1.0), 10, 4.0, 0.14, 2.0)
					break
	])


func _king_radial(r: float) -> void:
	var waves := 3 if enraged else 2
	for w in waves:
		seq.append([0.55 * r, func():
			var n := 18
			var off := randf() * TAU
			for i in n:
				var a := off + i * TAU / n
				var dir := Vector3(cos(a), 0, sin(a))
				Projectile.spawn(global_position + Vector3.UP * 1.4 + dir * 1.2, dir, 8.5, dmg * 0.8, Combat.ENEMY, Color(1, 0.75, 0.2), false)
			Sfx.play("magic", 0.8)
			Fx.ring(global_position, 2.0, Art.GOLD, 0.3)
		])
	seq.append([0.5, func(): pass])


func _king_chain(p: Player, r: float) -> void:
	seq.append([0.2, func():
		if not is_instance_valid(p) or p.dead:
			return
		var start := global_position
		var target := p.global_position + p.move_vel * 0.5
		var dir := target - start
		dir.y = 0.0
		var span := maxf(dir.length(), 4.0)
		dir = dir.normalized()
		var n := 6 if enraged else 5
		for i in n:
			var at := start + dir * (2.5 + i * (span + 3.0) / n)
			if not Game.I.dungeon.is_walk_world(at):
				break
			var zap := func():
				Combat.hit(at, 1.7, dmg, Combat.ENEMY, 8.0)
				Fx.burst(at + Vector3.UP * 0.5, Color(1, 0.85, 0.3), 10, 6.0, 0.14, 3.0)
				Sfx.play("zap", 0.6)
			Fx.telegraph(at, 1.7, (0.8 + i * 0.15) * r, zap, self)
		Sfx.play("zap", 0.8)
	])
	seq.append([1.2 * r, func(): pass])


func _king_teleport() -> void:
	seq.append([0.5, func():
		var d := Game.I.dungeon
		var pl := Player.I
		Fx.burst(global_position + Vector3.UP * 1.5, Art.GOLD, 20, 6.0, 0.2, 2.0)
		for attempt in 20:
			var t = d.random_tile_in_room(room_index, 2, RandomNumberGenerator.new())
			if t == null:
				break
			var pos := d.to_world(t)
			if pl == null or Combat.flat_dist(pos, pl.global_position) > 6.0:
				teleport(pos)
				break
		Fx.burst(global_position + Vector3.UP * 1.5, Art.GOLD, 20, 6.0, 0.2, 2.0)
		Sfx.play("portal", 0.7)
	])


# ---------- Смерть ----------

func kill() -> void:
	if dead:
		return
	super.kill()
	remove_from_group("enemies")
	collision_layer = 0
	collision_mask = 0
	dying = 0.0
	var g := Game.I
	Fx.burst(global_position + Vector3.UP * body_height * 0.5, Color(0.6, 0.15, 0.15) if kind != Kind.SPARK else Color(1, 0.6, 0.2), 14 if not is_boss else 50, 6.0, 0.18 if not is_boss else 0.3)
	Sfx.play("death", 0.5 if not is_boss else 1.0)
	if not no_reward:
		g.on_enemy_killed(self)
	if is_boss:
		g.on_boss_killed(self)
