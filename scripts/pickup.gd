class_name Pickup
extends Node3D
## Монеты, стрелы и еда, которые выпадают из врагов, сундуков и урн.

enum Kind { GOLD, ARROWS, HEAL }

var kind := Kind.GOLD
var amount := 1
var vel := Vector3.ZERO
var t := 0.0
var landed := false
var vis: Node3D


static func spawn(k: int, pos: Vector3, amt: int, pop := true) -> void:
	var p := Pickup.new()
	p.kind = k
	p.amount = amt
	p.landed = not pop
	if pop:
		p.vel = Vector3(randf_range(-3, 3), randf_range(4, 6.5), randf_range(-3, 3))
	Fx.root().add_child(p)
	p.position = pos + Vector3.UP * (0.8 if pop else 0.3)
	p.vis = Art.pivot(p, Vector3.ZERO, "Vis")
	match k:
		Kind.GOLD:
			Art.cyl(p.vis, Vector3.ZERO, Vector3(0.32, 0.035, 0.32), Art.mat(Art.GOLD, 0.9, 0.3, 1.2), Vector3(90, 0, 0))
		Kind.ARROWS:
			var wood := Art.mat(Color(0.55, 0.4, 0.25))
			for i in range(-1, 2):
				Art.box(p.vis, Vector3(i * 0.08, 0, 0), Vector3(0.05, 0.05, 0.7), wood, Vector3(0, i * 8, 0))
			Art.box(p.vis, Vector3.ZERO, Vector3(0.28, 0.1, 0.1), Art.mat(Color(0.5, 0.15, 0.1)))
		_:
			Art.ball(p.vis, Vector3.ZERO, Vector3.ONE * 0.38, Art.mat(Color(0.9, 0.15, 0.15), 0.0, 0.4, 0.4))
			Art.box(p.vis, Vector3(0, 0.22, 0), Vector3(0.05, 0.12, 0.05), Art.mat(Color(0.3, 0.6, 0.2)))


func _physics_process(delta: float) -> void:
	t += delta
	var pos := position
	if not landed:
		vel.y -= 20.0 * delta
		var nxt := pos + vel * delta
		if not Game.I.dungeon.is_walk_world(nxt):
			nxt.x = pos.x
			nxt.z = pos.z
			vel.x = 0.0
			vel.z = 0.0
		if nxt.y <= 0.3 and vel.y < 0.0:
			nxt.y = 0.3
			landed = true
		pos = nxt
	vis.rotation.y = t * 2.4
	vis.position.y = sin(t * 4.0) * 0.06 if landed else 0.0

	var p := Player.I
	if Game.I.state == Game.State.PLAYING and p != null and not p.dead and t > 0.45:
		var d := p.global_position + Vector3.UP * 0.3 - pos
		var flat := Vector2(d.x, d.z).length()
		if kind == Kind.GOLD and flat < 3.5:
			pos += d.normalized() * minf(d.length(), 9.0 * delta)
		if flat < 0.9 and _collect(p):
			queue_free()
			return
	position = pos


func _collect(p: Player) -> bool:
	var at := p.global_position + Vector3.UP * 2.0
	match kind:
		Kind.GOLD:
			p.gold += amount
			Sfx.play("coin", 0.6, 0.15)
			Hud.popup(at, "+%d" % amount, Art.GOLD, 0.8)
			return true
		Kind.ARROWS:
			p.arrows += amount
			Sfx.play("equip", 0.5)
			Hud.popup(at, "+%d стрел" % amount, Color(0.9, 0.85, 0.7), 0.8)
			return true
	if p.hp >= p.max_hp:
		return false
	p.heal(p.max_hp * 0.25)
	Sfx.play("magic", 0.6)
	return true
