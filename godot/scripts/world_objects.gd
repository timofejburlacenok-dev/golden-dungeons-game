class_name WorldObjects
extends RefCounted
## Алтарь заточки, портал, тотем исцеления и разбиваемые урны.


## Алтарь заточки: золото → +10% урона оружию.
class Shrine extends Node3D:
	static var current: Shrine
	var gem: MeshInstance3D

	static func cost(p: Player) -> int:
		return 30 + 25 * p.weapon.upgrades

	func _exit_tree() -> void:
		if current == self:
			current = null

	func _process(delta: float) -> void:
		gem.rotation.y += 1.6 * delta
		gem.position.y = 1.7 + sin(Time.get_ticks_msec() / 500.0) * 0.1

	func use(p: Player) -> void:
		var c := cost(p)
		if p.gold < c:
			Hud.popup(global_position + Vector3.UP * 2.5, "Не хватает золота", Color(1, 0.5, 0.4), 0.9)
			return
		p.gold -= c
		p.weapon.upgrades += 1
		Sfx.play("level")
		Fx.burst(gem.global_position, Art.GOLD, 20, 5.0, 0.14, 2.0)
		Hud.popup(global_position + Vector3.UP * 2.5, p.weapon.title() + "!", Art.GOLD, 1.2)


class Portal extends Node3D:
	var ring: Node3D
	var used := false
	var t := 0.0

	func _physics_process(delta: float) -> void:
		t += delta
		ring.rotation = Vector3(0, t * 0.7, sin(t) * 0.17)
		var p := Player.I
		if used or t < 1.5 or p == null or Game.I.state != Game.State.PLAYING:
			return
		if Combat.flat_dist(p.global_position, global_position) < 1.6:
			used = true
			Game.I.call_deferred("next_floor")


## Артефакт «Тотем исцеления».
class HealTotem extends Node3D:
	const RADIUS := 4.0
	var life := 6.0
	var tick := 0.0
	var top: MeshInstance3D

	func _physics_process(delta: float) -> void:
		life -= delta
		tick -= delta
		top.rotation += Vector3(1.0, 1.6, 0) * delta
		var p := Player.I
		if tick <= 0.0 and p != null and not p.dead:
			tick = 0.5
			if Combat.flat_dist(p.global_position, global_position) < RADIUS:
				p.heal(p.max_hp * 0.04, false)
				Fx.burst(p.global_position + Vector3.UP, Color(0.4, 1, 0.4), 3, 2.0, 0.1, 1.5)
		if life <= 0.0:
			Fx.burst(global_position + Vector3.UP, Color(0.4, 1, 0.4), 12, 4.0, 0.12, 1.5)
			queue_free()


## Разбиваемая урна. Совместима с Combat: team, dead, hit_radius, take_damage().
class Urn extends Node3D:
	var team := Combat.NEUTRAL
	var dead := false
	var hit_radius := 0.45
	var clay := Color.WHITE

	func take_damage(_amount: float, _source: Vector3, _knock := 0.0, _crit := false) -> bool:
		if dead:
			return false
		dead = true
		remove_from_group("hittable")
		Fx.burst(global_position + Vector3.UP * 0.4, clay, 10, 4.0, 0.15)
		Sfx.play("break", 0.7)
		var floor_num := Game.I.floor_num
		if randf() < 0.6:
			for i in randi_range(1, 2):
				Pickup.spawn(Pickup.Kind.GOLD, global_position, randi_range(1, 2) + floor_num / 2)
		if randf() < 0.12:
			Pickup.spawn(Pickup.Kind.ARROWS, global_position, randi_range(3, 5))
		if randf() < 0.05:
			Pickup.spawn(Pickup.Kind.HEAL, global_position, 1)
		queue_free()
		return true


static func shrine(pos: Vector3, parent: Node) -> Shrine:
	var s := Shrine.new()
	parent.add_child(s)
	s.position = pos
	var stone := Art.mat(Color(0.4, 0.38, 0.36))
	var gold := Art.mat(Art.GOLD, 0.85, 0.35, 0.5)
	Art.box(s, Vector3(0, 0.2, 0), Vector3(1.4, 0.4, 1.4), stone)
	Art.box(s, Vector3(0, 0.65, 0), Vector3(0.8, 0.5, 0.8), stone)
	Art.box(s, Vector3(0, 0.95, 0), Vector3(1.1, 0.15, 0.6), gold)
	s.gem = Art.box(s, Vector3(0, 1.7, 0), Vector3.ONE * 0.35, Art.mat(Color(1, 0.85, 0.3), 0.0, 0.2, 3.0), Vector3(45, 0, 45))
	Art.light(s, Vector3(0, 2, 0), Art.GOLD, 6.0, 1.4)
	Shrine.current = s
	return s


static func portal(pos: Vector3) -> void:
	var p := Portal.new()
	Fx.root().add_child(p)
	p.position = Vector3(pos.x, 0, pos.z)
	p.ring = Art.pivot(p, Vector3(0, 1.6, 0), "Ring")
	var gold := Art.mat(Art.GOLD, 0.9, 0.3, 2.5)
	for i in 14:
		var a := float(i) / 14.0 * TAU
		Art.box(p.ring, Vector3(cos(a) * 1.3, sin(a) * 1.3, 0), Vector3.ONE * 0.3, gold, Vector3(0, 0, rad_to_deg(a)))
	Art.cyl(p.ring, Vector3.ZERO, Vector3(2.3, 0.02, 2.3), Art.mat(Color(1, 0.85, 0.4), 0.0, 0.1, 3.0), Vector3(90, 0, 0))
	Art.light(p, Vector3(0, 1.6, 0), Color(1, 0.8, 0.4), 12.0, 2.5)
	Fx.ring(p.global_position, 4.0, Art.GOLD, 0.8)
	Sfx.play("portal")


static func heal_totem(pos: Vector3) -> void:
	var h := HealTotem.new()
	Fx.root().add_child(h)
	h.position = Vector3(pos.x, 0, pos.z)
	Art.box(h, Vector3(0, 0.15, 0), Vector3(0.7, 0.3, 0.7), Art.mat(Color(0.35, 0.3, 0.25)))
	Art.box(h, Vector3(0, 0.8, 0), Vector3(0.3, 1.2, 0.3), Art.mat(Art.GOLD, 0.8, 0.35, 0.5))
	h.top = Art.box(h, Vector3(0, 1.6, 0), Vector3.ONE * 0.4, Art.mat(Color(0.5, 1, 0.5), 0.0, 0.4, 3.0))
	Art.cyl(h, Vector3(0, 0.05, 0), Vector3(HealTotem.RADIUS * 2, 0.005, HealTotem.RADIUS * 2), Art.unlit(Color(0.4, 1, 0.4, 0.18)))
	Art.light(h, Vector3(0, 2, 0), Color(0.5, 1, 0.5), 7.0, 1.5)


static func urn(pos: Vector3, parent: Node, tint: Color) -> void:
	var u := Urn.new()
	u.clay = Color(0.6, 0.38, 0.22).lerp(tint, 0.3)
	u.add_to_group("hittable")
	parent.add_child(u)
	u.position = Vector3(pos.x, 0, pos.z)
	var m := Art.mat(u.clay)
	Art.cyl(u, Vector3(0, 0.35, 0), Vector3(0.55, 0.7, 0.55), m)
	Art.cyl(u, Vector3(0, 0.78, 0), Vector3(0.32, 0.2, 0.32), m)
	Art.cyl(u, Vector3(0, 0.45, 0), Vector3(0.58, 0.08, 0.58), Art.mat(Art.DARK_GOLD, 0.6, 0.5))
