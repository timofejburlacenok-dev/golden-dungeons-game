class_name Game
extends Node3D
## Главный узел: состояние игры, этажи, окружение, разведка карты, награды.

static var I: Game

enum State { TITLE, PLAYING, PAUSED, DEAD, VICTORY }

const FINAL_FLOOR := 5
const SAVE_PATH := "user://golden_dungeons.cfg"

var state := State.TITLE
var dungeon: Dungeon
var level_root: Node3D
var floor_num := 1
var best_floor := 0
var active_boss: Enemy
var portal_open := false
var endless := false
var run_time := 0.0
var enemies: Array = []
var minimap_img: Image
var minimap_tex: ImageTexture
var room_seen := {}

var env: Environment
var sun: DirectionalLight3D
var cam: CameraRig
var hud: Hud
var rng := RandomNumberGenerator.new()
var end_timer := -1.0
var end_state := State.DEAD
var victory_pos := Vector3.ZERO
var _last_tile := Vector2i(-999, -999)
var _map_dirty := false


func _ready() -> void:
	I = self
	process_mode = Node.PROCESS_MODE_ALWAYS
	rng.randomize()
	Art.init()
	add_child(Sfx.new())
	_build_environment()
	cam = CameraRig.new()
	add_child(cam)
	var layer := CanvasLayer.new()
	layer.process_mode = Node.PROCESS_MODE_ALWAYS
	add_child(layer)
	hud = Hud.new()
	layer.add_child(hud)
	_load()
	go_to_title()
	if "--autotest" in OS.get_cmdline_user_args():
		var at: Node = load("res://scripts/autotest.gd").new()
		add_child(at)


func _build_environment() -> void:
	var we := WorldEnvironment.new()
	env = Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.03, 0.03, 0.05)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.55, 0.5, 0.6)
	env.ambient_light_energy = 0.75
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.1
	env.glow_enabled = true
	env.glow_intensity = 0.45
	env.glow_bloom = 0.05
	env.glow_hdr_threshold = 1.3
	env.fog_enabled = true
	env.fog_density = 0.006
	env.fog_light_color = Color(0.03, 0.03, 0.05)
	env.ssao_enabled = true
	env.ssao_radius = 1.2
	env.ssao_intensity = 1.6
	we.environment = env
	add_child(we)
	sun = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-58, 25, 0)
	sun.light_color = Color(1.0, 0.9, 0.78)
	sun.light_energy = 0.55
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 50.0
	add_child(sun)


# ---------- Сохранение рекорда ----------

func _load() -> void:
	var cf := ConfigFile.new()
	if cf.load(SAVE_PATH) == OK:
		best_floor = int(cf.get_value("progress", "best_floor", 0))


func _save() -> void:
	var cf := ConfigFile.new()
	cf.set_value("progress", "best_floor", best_floor)
	cf.save(SAVE_PATH)


func _record() -> void:
	if floor_num > best_floor:
		best_floor = floor_num
		_save()


# ---------- Этажи ----------

func _clear_level() -> void:
	if level_root != null:
		remove_child(level_root)
		level_root.queue_free()
		level_root = null
	active_boss = null
	portal_open = false
	enemies = []
	room_seen = {}
	_last_tile = Vector2i(-999, -999)


func build_floor(n: int, spawn_enemies: bool) -> Vector3:
	_clear_level()
	level_root = Node3D.new()
	level_root.name = "Level"
	level_root.process_mode = Node.PROCESS_MODE_PAUSABLE
	add_child(level_root)
	var sz := mini(48 + 4 * n, 80)
	dungeon = Dungeon.new(sz, sz, mini(7 + n, 14), rng.randi())
	var start := LevelBuilder.build(dungeon, n, level_root, rng, spawn_enemies)
	var th := LevelBuilder.theme(n)
	env.fog_light_color = th["fog"]
	env.background_color = th["fog"]
	minimap_img = Image.create(sz, sz, false, Image.FORMAT_RGBA8)
	minimap_img.fill(Color(0, 0, 0, 0))
	minimap_tex = ImageTexture.create_from_image(minimap_img)
	return start


func _remove_player() -> void:
	var p := Player.I
	if p != null:
		remove_child(p)
		p.queue_free()
		Player.I = null


func go_to_title() -> void:
	get_tree().paused = false
	_remove_player()
	end_timer = -1.0
	floor_num = 1
	var start := build_floor(1, false)
	cam.orbit = true
	cam.dist = 26.0
	cam.snap(start)
	state = State.TITLE


func start_run() -> void:
	get_tree().paused = false
	_remove_player()
	end_timer = -1.0
	floor_num = 1
	endless = false
	run_time = 0.0
	var start := build_floor(1, true)
	Player.create(start)
	cam.orbit = false
	cam.dist = 21.0
	cam.yaw = 45.0
	cam.snap(start)
	state = State.PLAYING
	_explore()
	Hud.banner("Этаж 1", LevelBuilder.floor_name(1))
	Sfx.play("portal", 0.6)


func next_floor() -> void:
	if state != State.PLAYING or Player.I == null:
		return
	floor_num += 1
	_record()
	var start := build_floor(floor_num, true)
	var p := Player.I
	p.teleport(start)
	p.heal(p.max_hp * 0.25, false)
	cam.snap(start)
	_explore()
	var title := "Этаж %d" % floor_num
	if floor_num > FINAL_FLOOR:
		title = "Бездна %d" % (floor_num - FINAL_FLOOR)
	Hud.banner(title, LevelBuilder.floor_name(floor_num))
	Sfx.play("portal")


func continue_endless() -> void:
	endless = true
	state = State.PLAYING
	WorldObjects.portal(victory_pos)
	portal_open = true
	Hud.banner("Бесконечный режим", "Спускайтесь в Бездну, пока хватит сил")


func pause() -> void:
	if state != State.PLAYING:
		return
	state = State.PAUSED
	get_tree().paused = true


func resume() -> void:
	if state != State.PAUSED:
		return
	state = State.PLAYING
	get_tree().paused = false


func quit() -> void:
	get_tree().quit()


# ---------- Награды и события ----------

func _walkable_near(pos: Vector3) -> Vector3:
	if dungeon.is_walk_world(pos):
		return pos
	for r in range(1, 6):
		for k in 8:
			var a := k * TAU / 8.0
			var q := pos + Vector3(cos(a), 0, sin(a)) * r * 0.8
			if dungeon.is_walk_world(q):
				return q
	return Player.I.global_position if Player.I != null else pos


func drop_gear(pos: Vector3, rarity: int) -> void:
	var at := _walkable_near(pos)
	if randf() < 0.55:
		GearPickup.spawn(at, Loot.weapon(floor_num, rarity), null)
	else:
		GearPickup.spawn(at, null, Loot.armor(floor_num, rarity))


func on_enemy_killed(e: Enemy) -> void:
	var p := Player.I
	if p == null:
		return
	p.kills += 1
	p.add_xp(e.xp_reward)
	var pos := e.global_position
	var coins := mini(e.gold_reward, 6)
	if coins > 0 and (e.is_boss or randf() < 0.85):
		var each := maxi(1, e.gold_reward / coins)
		for i in coins:
			Pickup.spawn(Pickup.Kind.GOLD, pos, each + randi_range(0, 1))
	if e.is_boss:
		return
	if randf() < 0.1:
		Pickup.spawn(Pickup.Kind.ARROWS, pos, randi_range(3, 6))
	if randf() < 0.05:
		Pickup.spawn(Pickup.Kind.HEAL, pos, 1)
	var gear_chance := 0.18 if e.kind == Enemy.Kind.BRUTE else 0.035
	if randf() < gear_chance:
		drop_gear(pos, Loot.roll_rarity(floor_num, 0.05))


func on_boss_killed(e: Enemy) -> void:
	active_boss = null
	var pos := _walkable_near(e.global_position)
	CameraRig.shake(0.5)
	Sfx.play("level")
	drop_gear(pos + Vector3(2, 0, 0), Loot.Rarity.GOLDEN)
	drop_gear(pos + Vector3(-2, 0, 0), Loot.Rarity.RARE if randf() < 0.6 else Loot.Rarity.GOLDEN)
	Pickup.spawn(Pickup.Kind.HEAL, pos, 1)
	Pickup.spawn(Pickup.Kind.ARROWS, pos, 12)
	# Сражённые хранителем приспешники исчезают.
	for m in enemies:
		if is_instance_valid(m) and not m.dead and m.no_reward:
			m.kill()
	_record()
	if e.kind == Enemy.Kind.KING and not endless and floor_num >= FINAL_FLOOR:
		victory_pos = pos
		end_state = State.VICTORY
		end_timer = 2.5
		Hud.banner("Победа!", "Золотой Король пал")
		return
	WorldObjects.portal(pos)
	portal_open = true
	Hud.banner(e.display_name + " повержен!", "Портал на следующий этаж открыт")


func on_player_died() -> void:
	_record()
	end_state = State.DEAD
	end_timer = 1.8


# ---------- Каждый кадр ----------

func _physics_process(delta: float) -> void:
	Inp.update()
	enemies = get_tree().get_nodes_in_group("enemies")
	if end_timer >= 0.0:
		end_timer -= delta
		if end_timer < 0.0:
			state = end_state
	match state:
		State.PLAYING:
			if Inp.pause_down() and end_timer < 0.0:
				pause()
				return
			if end_timer < 0.0:
				run_time += delta
			var p := Player.I
			if p != null and not p.dead:
				dungeon.update_flow(dungeon.to_tile(p.global_position))
				_explore()
				_boss_check(p)
		State.PAUSED:
			if Inp.pause_down():
				resume()
	var tm := LevelBuilder.tiles_material()
	var pl := Player.I
	if pl != null and state != State.TITLE:
		tm.set_shader_parameter("cut_enabled", 1.0)
		tm.set_shader_parameter("player_pos", pl.global_position + Vector3.UP * 0.9)
	else:
		tm.set_shader_parameter("cut_enabled", 0.0)
	if _map_dirty:
		_map_dirty = false
		minimap_tex.update(minimap_img)


func _boss_check(p: Player) -> void:
	if active_boss != null and (not is_instance_valid(active_boss) or active_boss.dead):
		active_boss = null
	if active_boss != null:
		return
	var in_boss_room := dungeon.room_at(p.global_position) == dungeon.boss_room
	for e in enemies:
		if e.is_boss and not e.dead:
			if in_boss_room and not e.boss_active:
				e.activate_boss()
				Hud.banner(e.display_name, "Хранитель этажа")
			if e.boss_active:
				active_boss = e
			return


func _explore() -> void:
	var p := Player.I
	if p == null or dungeon == null:
		return
	var t := dungeon.to_tile(p.global_position)
	if t == _last_tile:
		return
	_last_tile = t
	var r := 6
	for y in range(t.y - r, t.y + r + 1):
		for x in range(t.x - r, t.x + r + 1):
			if (x - t.x) * (x - t.x) + (y - t.y) * (y - t.y) <= r * r:
				_reveal(x, y)
	var ri := dungeon.room_at(p.global_position)
	if ri >= 0 and not room_seen.has(ri):
		room_seen[ri] = true
		var rr := dungeon.rooms[ri]
		for y in range(rr.position.y - 1, rr.end.y + 1):
			for x in range(rr.position.x - 1, rr.end.x + 1):
				_reveal(x, y)


func _reveal(x: int, y: int) -> void:
	if x < 0 or y < 0 or x >= dungeon.w or y >= dungeon.h:
		return
	var i := dungeon.idx(x, y)
	if dungeon.explored[i] == 1:
		return
	var c := Color(0, 0, 0, 0)
	if dungeon.walk[i] == 1:
		c = Color(0.62, 0.36, 0.3, 0.92) if dungeon.room[i] == dungeon.boss_room else Color(0.5, 0.47, 0.42, 0.9)
	elif dungeon.wall[i] == 1:
		c = Color(0.95, 0.75, 0.3, 1.0)
	else:
		return
	dungeon.explored[i] = 1
	minimap_img.set_pixel(x, y, c)
	_map_dirty = true
