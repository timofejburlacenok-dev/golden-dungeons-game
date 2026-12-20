class_name Dungeon
extends RefCounted
## Процедурное подземелье на сетке: комнаты, коридоры, стены,
## поле путей (BFS от игрока) для ИИ врагов и проверка прямой видимости.

const TILE := 2.0
const INF := 1 << 30
const DIRS8 := [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1),
	Vector2i(1, 1), Vector2i(1, -1), Vector2i(-1, 1), Vector2i(-1, -1)]

var w := 0
var h := 0
var walk := PackedByteArray()
var wall := PackedByteArray()
var explored := PackedByteArray()
var room := PackedInt32Array()
var dist := PackedInt32Array()
var rooms: Array[Rect2i] = []
var start_room := 0
var boss_room := 0

var _rng := RandomNumberGenerator.new()
var _used := {}
var _flow_target := Vector2i(-999, -999)


func _init(width: int, height: int, room_count: int, seed_value: int) -> void:
	w = width
	h = height
	var n := w * h
	walk.resize(n)
	wall.resize(n)
	explored.resize(n)
	room.resize(n)
	dist.resize(n)
	room.fill(-1)
	dist.fill(INF)
	_rng.seed = seed_value
	_generate(room_count)


func _ri(a: int, b_excl: int) -> int:
	return _rng.randi_range(a, maxi(a, b_excl - 1))


func idx(x: int, y: int) -> int:
	return x + y * w


func is_walk(x: int, y: int) -> bool:
	return x >= 0 and y >= 0 and x < w and y < h and walk[x + y * w] == 1


func is_wall(x: int, y: int) -> bool:
	return x >= 0 and y >= 0 and x < w and y < h and wall[x + y * w] == 1


func center(r: int) -> Vector2i:
	return rooms[r].position + rooms[r].size / 2


func to_world(t: Vector2i) -> Vector3:
	return Vector3(t.x * TILE + TILE * 0.5, 0.0, t.y * TILE + TILE * 0.5)


func to_tile(p: Vector3) -> Vector2i:
	return Vector2i(floori(p.x / TILE), floori(p.z / TILE))


func is_walk_world(p: Vector3) -> bool:
	var t := to_tile(p)
	return is_walk(t.x, t.y)


func room_at(p: Vector3) -> int:
	var t := to_tile(p)
	if t.x < 0 or t.y < 0 or t.x >= w or t.y >= h:
		return -1
	return room[idx(t.x, t.y)]


func _generate(room_count: int) -> void:
	var bs := 12
	rooms.append(Rect2i(_ri(3, w - bs - 3), _ri(3, h - bs - 3), bs, bs))
	boss_room = 0
	var tries := 0
	while rooms.size() < room_count and tries < 800:
		tries += 1
		var rw := _ri(5, 11)
		var rh := _ri(5, 11)
		var r := Rect2i(_ri(2, w - rw - 2), _ri(2, h - rh - 2), rw, rh)
		var ok := true
		for o in rooms:
			if Rect2i(o.position - Vector2i(3, 3), o.size + Vector2i(6, 6)).intersects(r):
				ok = false
				break
		if ok:
			rooms.append(r)

	# Старт — комната, самая далёкая от логова босса.
	start_room = 1 if rooms.size() > 1 else 0
	var best := -1
	for i in range(1, rooms.size()):
		var d := (center(i) - center(boss_room)).length_squared()
		if d > best:
			best = d
			start_room = i

	for i in rooms.size():
		var r := rooms[i]
		for x in range(r.position.x, r.end.x):
			for y in range(r.position.y, r.end.y):
				walk[idx(x, y)] = 1
				room[idx(x, y)] = i

	# Колонны в больших залах (коридоры прорежут их, если пройдут насквозь).
	for i in rooms.size():
		if i == start_room:
			continue
		var r := rooms[i]
		if r.size.x < 8 or r.size.y < 8:
			continue
		for p in [Vector2i(r.position.x + 2, r.position.y + 2), Vector2i(r.end.x - 3, r.position.y + 2),
				Vector2i(r.position.x + 2, r.end.y - 3), Vector2i(r.end.x - 3, r.end.y - 3)]:
			walk[idx(p.x, p.y)] = 0

	# Остовное дерево (Прим) + пара дополнительных петель.
	var connected: Array[int] = [0]
	var remaining: Array[int] = []
	for i in range(1, rooms.size()):
		remaining.append(i)
	while not remaining.is_empty():
		var ba := 0
		var bb := remaining[0]
		var bd := INF
		for a in connected:
			for b in remaining:
				var d := (center(a) - center(b)).length_squared()
				if d < bd:
					bd = d
					ba = a
					bb = b
		_corridor(center(ba), center(bb))
		connected.append(bb)
		remaining.erase(bb)
	if rooms.size() > 3:
		for k in 2:
			var a := _rng.randi_range(0, rooms.size() - 1)
			var b := _rng.randi_range(0, rooms.size() - 1)
			if a != b and Vector2(center(a) - center(b)).length() < 26.0:
				_corridor(center(a), center(b))

	for x in w:
		for y in h:
			if walk[idx(x, y)] == 1:
				continue
			for d in DIRS8:
				if is_walk(x + d.x, y + d.y):
					wall[idx(x, y)] = 1
					break


func _corridor(a: Vector2i, b: Vector2i) -> void:
	var corner := Vector2i(b.x, a.y) if _rng.randi_range(0, 1) == 0 else Vector2i(a.x, b.y)
	_carve_line(a, corner)
	_carve_line(corner, b)


func _carve_line(a: Vector2i, b: Vector2i) -> void:
	for x in range(mini(a.x, b.x), maxi(a.x, b.x) + 2):
		for y in range(mini(a.y, b.y), maxi(a.y, b.y) + 2):
			if x >= 1 and y >= 1 and x < w - 1 and y < h - 1:
				walk[idx(x, y)] = 1


## Случайная свободная клетка комнаты (не повторяется).
func random_tile_in_room(r: int, margin: int, rng: RandomNumberGenerator) -> Variant:
	var rr := rooms[r]
	for i in 40:
		var x := rng.randi_range(rr.position.x + margin, maxi(rr.position.x + margin, rr.end.x - margin - 1))
		var y := rng.randi_range(rr.position.y + margin, maxi(rr.position.y + margin, rr.end.y - margin - 1))
		var t := Vector2i(x, y)
		if not is_walk(x, y) or _used.has(t):
			continue
		_used[t] = true
		return t
	return null


func reserve(t: Vector2i) -> void:
	_used[t] = true


# ---------- Поле путей ----------

func _can_step(c: Vector2i, d: Vector2i) -> bool:
	if not is_walk(c.x + d.x, c.y + d.y):
		return false
	if d.x != 0 and d.y != 0:
		return is_walk(c.x + d.x, c.y) and is_walk(c.x, c.y + d.y)
	return true


func update_flow(target: Vector2i) -> void:
	if target == _flow_target:
		return
	_flow_target = target
	dist.fill(INF)
	if not is_walk(target.x, target.y):
		return
	dist[idx(target.x, target.y)] = 0
	var queue: Array[Vector2i] = [target]
	var head := 0
	while head < queue.size():
		var c := queue[head]
		head += 1
		var nd := dist[idx(c.x, c.y)] + 1
		for d in DIRS8:
			if not _can_step(c, d):
				continue
			var ni := idx(c.x + d.x, c.y + d.y)
			if dist[ni] > nd:
				dist[ni] = nd
				queue.append(Vector2i(c.x + d.x, c.y + d.y))


func flow_direction(from: Vector3) -> Vector3:
	var t := to_tile(from)
	var here_walk := is_walk(t.x, t.y)
	var best := t
	var best_d: int = dist[idx(t.x, t.y)] if here_walk else INF
	for d in DIRS8:
		var n: Vector2i = t + d
		if not is_walk(n.x, n.y):
			continue
		if here_walk and not _can_step(t, d):
			continue
		var nd := dist[idx(n.x, n.y)]
		if nd < best_d:
			best_d = nd
			best = n
	if best == t:
		return Vector3.ZERO
	var dir := to_world(best) - from
	dir.y = 0.0
	return dir.normalized()


# ---------- Видимость ----------

func line_of_sight(a: Vector3, b: Vector3, radius := 0.0) -> bool:
	if not _ray(a, b):
		return false
	if radius <= 0.0:
		return true
	var d := b - a
	d.y = 0.0
	if d.length_squared() < 0.01:
		return true
	var perp := Vector3(-d.z, 0.0, d.x).normalized() * radius
	return _ray(a + perp, b + perp) and _ray(a - perp, b - perp)


func _ray(a: Vector3, b: Vector3) -> bool:
	var d := b - a
	d.y = 0.0
	var steps := maxi(1, ceili(d.length() / 0.5))
	for i in steps + 1:
		if not is_walk_world(a + d * (float(i) / steps)):
			return false
	return true
