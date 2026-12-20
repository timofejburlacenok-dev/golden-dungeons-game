class_name Fx
extends RefCounted
## Визуальные эффекты: осколки, кольца, следы ударов, предупреждающие круги, мерцание факелов.

static var shard_count := 0
static var _arcs := {}


class Shard extends MeshInstance3D:
	var velocity := Vector3.ZERO
	var life := 0.6
	var max_life := 0.6
	var spin := Vector3.ZERO
	var base_scale := Vector3.ONE

	func _ready() -> void:
		Fx.shard_count += 1
		max_life = maxf(life, 0.01)
		base_scale = scale
		spin = Vector3(randf_range(-1, 1), randf_range(-1, 1), randf_range(-1, 1)) * 12.0

	func _exit_tree() -> void:
		Fx.shard_count -= 1

	func _process(delta: float) -> void:
		velocity.y -= 20.0 * delta
		var p := position + velocity * delta
		if p.y < 0.05:
			p.y = 0.05
			velocity.y = -velocity.y * 0.35
			velocity.x *= 0.6
			velocity.z *= 0.6
		position = p
		rotation += spin * delta
		life -= delta
		scale = base_scale * clampf(life / max_life * 1.5, 0.001, 1.0)
		if life <= 0.0:
			queue_free()


class FadeDisc extends MeshInstance3D:
	var duration := 0.4
	var from_r := 0.3
	var to_r := 4.0
	var color := Color.WHITE
	var m: StandardMaterial3D
	var t := 0.0

	func _process(delta: float) -> void:
		t += delta
		var k := clampf(t / duration, 0.0, 1.0)
		var r := lerpf(from_r, to_r, 1.0 - (1.0 - k) * (1.0 - k))
		scale = Vector3(r * 2.0, 0.01, r * 2.0)
		m.albedo_color = Color(color.r, color.g, color.b, color.a * (1.0 - k))
		if k >= 1.0:
			queue_free()


class SlashFx extends MeshInstance3D:
	var m: StandardMaterial3D
	var color := Color.WHITE
	var t := 0.0

	func _process(delta: float) -> void:
		t += delta
		var k := t / 0.16
		m.albedo_color = Color(color.r, color.g, color.b, color.a * maxf(0.0, 1.0 - k))
		scale *= 1.0 + delta * 1.5
		if k >= 1.0:
			queue_free()


## Красный круг атаки врага: заполняется, затем срабатывает.
class Telegraph extends Node3D:
	var radius := 2.0
	var duration := 1.0
	var t := 0.0
	var on_done: Callable
	var owner_enemy: Node = null
	var has_owner := false
	var inner: MeshInstance3D

	func _process(delta: float) -> void:
		if has_owner and (not is_instance_valid(owner_enemy) or owner_enemy.dead):
			queue_free()
			return
		t += delta
		var k := clampf(t / duration, 0.0, 1.0)
		inner.scale = Vector3(radius * 2.0 * k + 0.001, 0.005, radius * 2.0 * k + 0.001)
		if t >= duration:
			var cb := on_done
			on_done = Callable()
			queue_free()
			if cb.is_valid():
				cb.call()


class Flicker extends Node3D:
	var lamp: OmniLight3D
	var flame: Node3D
	var base_energy := 1.0
	var base_scale := Vector3.ONE
	var phase := 0.0

	var _inited := false

	func _process(delta: float) -> void:
		if not _inited:
			# Детали факела создаются уже после add_child, поэтому базу берём здесь.
			_inited = true
			phase = randf() * 100.0
			if lamp: base_energy = lamp.light_energy
			if flame: base_scale = flame.scale
		phase += delta
		var n := 0.5 + 0.25 * sin(phase * 9.0) + 0.25 * sin(phase * 23.0 + 1.7)
		if lamp: lamp.light_energy = base_energy * (0.75 + 0.45 * n)
		if flame: flame.scale = base_scale * (0.85 + 0.3 * n)


static func root() -> Node:
	return Game.I.level_root


static func burst(pos: Vector3, color: Color, count := 10, speed := 5.0, size := 0.18, emit := 0.0) -> void:
	if shard_count > 300:
		count = mini(count, 3)
	var m := Art.mat(color, 0.0, 0.8, emit)
	for i in count:
		var s := Shard.new()
		s.mesh = Art.BOX
		s.material_override = m
		s.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		s.scale = Vector3.ONE * size * randf_range(0.6, 1.3)
		s.velocity = Vector3(randf_range(-1, 1), randf_range(-1, 1), randf_range(-1, 1)).normalized() * speed * randf() + Vector3.UP * speed * 0.7
		s.life = randf_range(0.4, 0.9)
		root().add_child(s)
		s.position = pos


static func ring(pos: Vector3, radius: float, color: Color, duration := 0.4) -> void:
	var d := FadeDisc.new()
	d.mesh = Art.CYL
	d.m = Art.unlit(Color(color.r, color.g, color.b, 0.6))
	d.material_override = d.m
	d.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	d.color = Color(color.r, color.g, color.b, 0.6)
	d.to_r = radius
	d.duration = duration
	d.scale = Vector3(0.01, 0.01, 0.01)
	root().add_child(d)
	d.position = Vector3(pos.x, 0.07, pos.z)


static func slash(pos: Vector3, forward: Vector3, reach: float, arc_deg: float, color: Color) -> void:
	var key := clampi(roundi(arc_deg / 10.0) * 10, 20, 360)
	if not _arcs.has(key):
		_arcs[key] = _build_arc(key)
	var s := SlashFx.new()
	s.mesh = _arcs[key]
	s.m = Art.unlit(Color(color.r, color.g, color.b, 0.55))
	s.material_override = s.m
	s.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	s.color = Color(color.r, color.g, color.b, 0.55)
	root().add_child(s)
	s.position = pos
	s.rotation.y = Art.yaw_of(forward)
	s.scale = Vector3.ONE * reach


static func _build_arc(deg: int) -> ArrayMesh:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var seg := 18
	for i in seg:
		var a0 := deg_to_rad(-deg * 0.5 + deg * float(i) / seg)
		var a1 := deg_to_rad(-deg * 0.5 + deg * float(i + 1) / seg)
		var d0 := Vector3(-sin(a0), 0.0, -cos(a0))
		var d1 := Vector3(-sin(a1), 0.0, -cos(a1))
		st.add_vertex(d0 * 0.55)
		st.add_vertex(d0)
		st.add_vertex(d1)
		st.add_vertex(d0 * 0.55)
		st.add_vertex(d1)
		st.add_vertex(d1 * 0.55)
	return st.commit()


static func telegraph(pos: Vector3, radius: float, duration: float, on_done: Callable, owner_enemy: Node = null) -> void:
	var tg := Telegraph.new()
	tg.radius = radius
	tg.duration = maxf(duration, 0.05)
	tg.on_done = on_done
	tg.owner_enemy = owner_enemy
	tg.has_owner = owner_enemy != null
	root().add_child(tg)
	tg.position = Vector3(pos.x, 0.0, pos.z)
	Art.cyl(tg, Vector3(0, 0.05, 0), Vector3(radius * 2.0, 0.005, radius * 2.0), Art.unlit(Color(1.0, 0.15, 0.1, 0.22)))
	tg.inner = Art.cyl(tg, Vector3(0, 0.06, 0), Vector3(0.001, 0.005, 0.001), Art.unlit(Color(1.0, 0.25, 0.1, 0.45)))
