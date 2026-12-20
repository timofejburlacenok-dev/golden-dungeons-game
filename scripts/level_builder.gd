class_name LevelBuilder
extends RefCounted
## Превращает сетку Dungeon в 3D-уровень и расставляет содержимое.

const THEMES := [
	{"name": "Забытые катакомбы", "floor_a": Color(0.36, 0.36, 0.4), "floor_b": Color(0.3, 0.3, 0.34),
		"wall_a": Color(0.25, 0.25, 0.3), "wall_b": Color(0.21, 0.21, 0.26), "banner": Color(0.2, 0.3, 0.6),
		"fog": Color(0.03, 0.03, 0.05), "torch": Color(1.0, 0.6, 0.25)},
	{"name": "Песчаные залы", "floor_a": Color(0.62, 0.52, 0.36), "floor_b": Color(0.55, 0.45, 0.3),
		"wall_a": Color(0.5, 0.4, 0.26), "wall_b": Color(0.44, 0.35, 0.22), "banner": Color(0.6, 0.15, 0.1),
		"fog": Color(0.07, 0.05, 0.03), "torch": Color(1.0, 0.7, 0.35)},
	{"name": "Мшистые глубины", "floor_a": Color(0.3, 0.38, 0.28), "floor_b": Color(0.24, 0.32, 0.22),
		"wall_a": Color(0.22, 0.3, 0.22), "wall_b": Color(0.18, 0.25, 0.18), "banner": Color(0.25, 0.5, 0.2),
		"fog": Color(0.02, 0.05, 0.03), "torch": Color(0.7, 1.0, 0.5)},
	{"name": "Багровая кузня", "floor_a": Color(0.38, 0.22, 0.2), "floor_b": Color(0.3, 0.16, 0.15),
		"wall_a": Color(0.26, 0.14, 0.13), "wall_b": Color(0.2, 0.1, 0.1), "banner": Color(0.1, 0.1, 0.1),
		"fog": Color(0.08, 0.02, 0.02), "torch": Color(1.0, 0.4, 0.15)},
	{"name": "Тронный зал Золотого Короля", "floor_a": Color(0.16, 0.14, 0.13), "floor_b": Color(0.4, 0.32, 0.14),
		"wall_a": Color(0.12, 0.11, 0.1), "wall_b": Color(0.18, 0.15, 0.1), "banner": Color(0.55, 0.08, 0.1),
		"fog": Color(0.05, 0.04, 0.02), "torch": Color(1.0, 0.8, 0.3)},
]
const CHUNK := 12

static var _tiles_mat: ShaderMaterial


## Общий материал пола и стен (стены растворяются между камерой и героем).
static func tiles_material() -> ShaderMaterial:
	if _tiles_mat == null:
		_tiles_mat = ShaderMaterial.new()
		_tiles_mat.shader = load("res://shaders/tiles.gdshader")
	return _tiles_mat


static func theme(floor_num: int) -> Dictionary:
	return THEMES[(floor_num - 1) % THEMES.size()]


static func floor_name(floor_num: int) -> String:
	if floor_num <= THEMES.size():
		return THEMES[floor_num - 1]["name"]
	return "Бездна %d · %s" % [floor_num - THEMES.size(), theme(floor_num)["name"]]


## Строит уровень и возвращает стартовую точку героя.
static func build(d: Dungeon, floor_num: int, root: Node3D, rng: RandomNumberGenerator, spawn_enemies: bool) -> Vector3:
	var th := theme(floor_num)
	var T := Dungeon.TILE
	_build_tiles(d, root, th, rng)
	_build_wall_collision(d, root)

	for i in d.rooms.size():
		_wall_decor(d, i, root, rng, th)
		var r := d.rooms[i]
		for x in range(r.position.x, r.end.x):
			for y in range(r.position.y, r.end.y):
				if d.is_walk(x, y) and rng.randf() < 0.035:
					_rubble(root, d.to_world(Vector2i(x, y)), rng, th)
	for k in 6:
		var gt = d.random_tile_in_room(d.boss_room, 1, rng)
		if gt != null:
			_gold_pile(root, d.to_world(gt), rng)

	var start := d.to_world(d.center(d.start_room))
	d.reserve(d.center(d.start_room))
	d.reserve(d.center(d.boss_room))

	for i in d.rooms.size():
		var is_start := i == d.start_room
		var is_boss := i == d.boss_room
		var urns := 4 if is_boss else rng.randi_range(2, 4)
		for k in urns:
			var ut = d.random_tile_in_room(i, 0, rng)
			if ut != null:
				WorldObjects.urn(d.to_world(ut) + _jitter(rng, 0.4), root, th["floor_b"])
		if is_start:
			if floor_num == 1:
				var ct = d.random_tile_in_room(i, 1, rng)
				if ct != null:
					Chest.spawn(d.to_world(ct), false, rng.randi_range(0, 3) * 90.0, root)
			else:
				WorldObjects.shrine(start + Vector3(T * 1.5, 0, T * 1.5), root)
			continue
		if not spawn_enemies:
			continue
		if is_boss:
			var boss_kind := Enemy.Kind.KING if floor_num % 5 == 0 else Enemy.Kind.GUARDIAN
			Enemy.spawn(boss_kind, d.to_world(d.center(i)), floor_num, root, i)
			continue
		if rng.randf() < 0.45:
			var cht = d.random_tile_in_room(i, 1, rng)
			if cht != null:
				Chest.spawn(d.to_world(cht), false, rng.randi_range(0, 3) * 90.0, root)
		if rng.randf() < 0.3:
			var at = d.random_tile_in_room(i, 1, rng)
			if at != null:
				Pickup.spawn(Pickup.Kind.ARROWS, d.to_world(at), 8, false)
		var count := mini(9, 2 + floor_num / 2 + rng.randi_range(0, 2))
		for k in count:
			var et = d.random_tile_in_room(i, 1, rng)
			if et != null:
				Enemy.spawn(_pick_enemy(floor_num, rng), d.to_world(et) + _jitter(rng, 0.5), floor_num, root, i)
	return start


static func _pick_enemy(floor_num: int, rng: RandomNumberGenerator) -> int:
	var roll := rng.randi_range(0, 99)
	if floor_num == 1:
		if roll < 60: return Enemy.Kind.GHOUL
		if roll < 85: return Enemy.Kind.ARCHER
		return Enemy.Kind.SPARK
	if roll < 40: return Enemy.Kind.GHOUL
	if roll < 62: return Enemy.Kind.ARCHER
	if roll < 80: return Enemy.Kind.SPARK
	return Enemy.Kind.BRUTE


static func _jitter(rng: RandomNumberGenerator, a: float) -> Vector3:
	return Vector3(rng.randf_range(-a, a), 0, rng.randf_range(-a, a))


## Пол и стены — блоками MultiMesh (кусками, чтобы свет отсекался по частям).
static func _build_tiles(d: Dungeon, root: Node3D, th: Dictionary, rng: RandomNumberGenerator) -> void:
	var T := Dungeon.TILE
	var tile_mat := tiles_material()
	var gold_mat := Art.mat(Art.DARK_GOLD, 0.5, 0.5)
	var boss_rect := d.rooms[d.boss_room]
	for cy in range(0, d.h, CHUNK):
		for cx in range(0, d.w, CHUNK):
			var tx: Array[Transform3D] = []
			var tc: Array[Color] = []
			var gx: Array[Transform3D] = []
			for y in range(cy, mini(cy + CHUNK, d.h)):
				for x in range(cx, mini(cx + CHUNK, d.w)):
					var c := d.to_world(Vector2i(x, y))
					var i := d.idx(x, y)
					if d.walk[i] == 1:
						var xf := Transform3D(Basis.from_scale(Vector3(T, 0.3, T)), c + Vector3(0, -0.15 + rng.randf() * 0.015, 0))
						var in_boss := d.room[i] == d.boss_room
						var lx := x - boss_rect.position.x
						var ly := y - boss_rect.position.y
						var bw := boss_rect.size.x
						var bh := boss_rect.size.y
						var frame := (lx == 1 or lx == bw - 2) and ly >= 1 and ly <= bh - 2
						frame = frame or ((ly == 1 or ly == bh - 2) and lx >= 1 and lx <= bw - 2)
						if in_boss and frame:
							gx.append(xf)
						else:
							tx.append(xf)
							var base: Color = th["floor_b"] if rng.randf() < 0.3 else th["floor_a"]
							tc.append(base * rng.randf_range(0.92, 1.06))
					elif d.wall[i] == 1:
						var hgt := 1.6 + rng.randi_range(0, 2) * 0.2
						tx.append(Transform3D(Basis.from_scale(Vector3(T, hgt, T)), c + Vector3(0, hgt * 0.5, 0)))
						var wc: Color = th["wall_a"] if rng.randf() < 0.5 else th["wall_b"]
						tc.append(wc * rng.randf_range(0.9, 1.08))
			_multimesh(root, tx, tc, tile_mat)
			_multimesh(root, gx, [], gold_mat)


static func _multimesh(root: Node3D, xforms: Array[Transform3D], colors: Array, m: Material) -> void:
	if xforms.is_empty():
		return
	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.use_colors = not colors.is_empty()
	mm.mesh = Art.BOX
	mm.instance_count = xforms.size()
	for i in xforms.size():
		mm.set_instance_transform(i, xforms[i])
		if mm.use_colors:
			mm.set_instance_color(i, colors[i])
	var mmi := MultiMeshInstance3D.new()
	mmi.multimesh = mm
	mmi.material_override = m
	root.add_child(mmi)


## Столкновения со стенами: один бокс на каждый горизонтальный отрезок стены.
static func _build_wall_collision(d: Dungeon, root: Node3D) -> void:
	var T := Dungeon.TILE
	var sb := StaticBody3D.new()
	sb.collision_layer = 1
	sb.collision_mask = 0
	root.add_child(sb)
	for y in d.h:
		var x := 0
		while x < d.w:
			if d.walk[d.idx(x, y)] == 0 and d.wall[d.idx(x, y)] == 1:
				var x0 := x
				while x < d.w and d.walk[d.idx(x, y)] == 0 and d.wall[d.idx(x, y)] == 1:
					x += 1
				var cs := CollisionShape3D.new()
				var bs := BoxShape3D.new()
				bs.size = Vector3((x - x0) * T, 3.0, T)
				cs.shape = bs
				sb.add_child(cs)
				cs.position = Vector3((x0 + (x - x0) * 0.5) * T, 1.5, (y + 0.5) * T)
			else:
				x += 1


static func _wall_decor(d: Dungeon, ri: int, root: Node3D, rng: RandomNumberGenerator, th: Dictionary) -> void:
	var spots := []
	var r := d.rooms[ri]
	for x in range(r.position.x, r.end.x):
		for y in range(r.position.y, r.end.y):
			if not d.is_walk(x, y):
				continue
			for dir in [Vector2i.UP, Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT]:
				var n: Vector2i = Vector2i(x, y) + dir
				if d.is_wall(n.x, n.y) and not d.is_walk(n.x, n.y):
					spots.append([Vector2i(x, y), dir])
	spots.shuffle()
	var torches := 3 if r.size.x * r.size.y > 70 else 2
	var banners := rng.randi_range(1, 2)
	var placed: Array[Vector2i] = []
	for s in spots:
		var tile: Vector2i = s[0]
		var far := true
		for p in placed:
			if (p - tile).length_squared() < 9:
				far = false
				break
		if not far:
			continue
		var dw := Vector3(s[1].x, 0, s[1].y)
		var base := d.to_world(tile) + dw * (Dungeon.TILE * 0.5 - 0.08)
		if torches > 0:
			_torch(root, base, dw, th)
			torches -= 1
			placed.append(tile)
		elif banners > 0:
			_banner(root, base, dw, th)
			banners -= 1
			placed.append(tile)
		else:
			break


static func _torch(root: Node3D, wall_pos: Vector3, to_wall: Vector3, th: Dictionary) -> void:
	var f := Fx.Flicker.new()
	root.add_child(f)
	f.position = wall_pos + Vector3.UP * 1.2
	f.rotation.y = Art.yaw_of(-to_wall)
	Art.box(f, Vector3(0, 0, -0.15), Vector3(0.12, 0.5, 0.12), Art.mat(Color(0.35, 0.22, 0.12)), Vector3(-30, 0, 0))
	f.flame = Art.box(f, Vector3(0, 0.3, -0.3), Vector3(0.22, 0.3, 0.22), Art.mat(th["torch"], 0.0, 1.0, 2.2))
	f.lamp = Art.light(f, Vector3(0, 0.1, -1.3), th["torch"], 10.0, 1.3)


static func _banner(root: Node3D, wall_pos: Vector3, to_wall: Vector3, th: Dictionary) -> void:
	var b := Art.pivot(root, wall_pos + Vector3.UP * 0.95, "Banner")
	b.rotation.y = Art.yaw_of(-to_wall)
	Art.box(b, Vector3.ZERO, Vector3(0.8, 1.2, 0.05), Art.mat(th["banner"]))
	Art.box(b, Vector3(0, 0.1, -0.03), Vector3(0.3, 0.3, 0.02), Art.mat(Art.GOLD, 0.7, 0.4, 0.6), Vector3(0, 0, 45))
	Art.box(b, Vector3(0, 0.62, -0.02), Vector3(1, 0.08, 0.08), Art.mat(Color(0.3, 0.2, 0.1)))


static func _rubble(root: Node3D, c: Vector3, rng: RandomNumberGenerator, th: Dictionary) -> void:
	var m := Art.mat(th["wall_a"] if rng.randf() < 0.5 else Color(0.85, 0.82, 0.75))
	for i in rng.randi_range(2, 4):
		var s := 0.15 + rng.randf() * 0.25
		Art.box(root, c + _jitter(rng, 0.7) + Vector3.UP * s * 0.4, Vector3.ONE * s, m, Vector3(0, rng.randi_range(0, 89), 0))


static func _gold_pile(root: Node3D, c: Vector3, rng: RandomNumberGenerator) -> void:
	var m := Art.mat(Art.GOLD, 0.8, 0.35, 0.25)
	for i in rng.randi_range(5, 8):
		var s := 0.2 + rng.randf() * 0.2
		Art.box(root, c + _jitter(rng, 0.5) + Vector3.UP * (s * 0.5 + (0.25 if i > 4 else 0.0)), Vector3.ONE * s, m, Vector3(0, rng.randi_range(0, 89), 0))
