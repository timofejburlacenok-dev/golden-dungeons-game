class_name Chest
extends Node3D
## Сундук: E — открыть. Золотой сундук появляется после победы над стражем.

var opened := false
var golden := false
var lid: Node3D
var _open_t := -1.0


static func spawn(pos: Vector3, is_golden: bool, yaw_deg: float, parent: Node) -> Chest:
	var c := Chest.new()
	c.golden = is_golden
	c.add_to_group("chest")
	parent.add_child(c)
	c.position = Vector3(pos.x, 0, pos.z)
	c.rotation_degrees.y = yaw_deg
	var body := Art.mat(Art.GOLD, 0.8, 0.35, 0.6) if is_golden else Art.mat(Color(0.45, 0.28, 0.14))
	var trim := Art.mat(Color(0.2, 0.12, 0.05)) if is_golden else Art.mat(Art.GOLD, 0.8, 0.4, 0.3)
	var m := Art.pivot(c, Vector3.ZERO, "Model")
	m.scale = Vector3.ONE * (1.35 if is_golden else 1.0)
	Art.box(m, Vector3(0, 0.3, 0), Vector3(1, 0.6, 0.7), body)
	Art.box(m, Vector3(0, 0.3, 0), Vector3(1.04, 0.1, 0.74), trim)
	Art.box(m, Vector3(-0.4, 0.3, 0), Vector3(0.08, 0.62, 0.74), trim)
	Art.box(m, Vector3(0.4, 0.3, 0), Vector3(0.08, 0.62, 0.74), trim)
	c.lid = Art.pivot(m, Vector3(0, 0.6, 0.35), "Lid")
	Art.box(c.lid, Vector3(0, 0.12, -0.35), Vector3(1, 0.25, 0.7), body)
	Art.box(c.lid, Vector3(0, 0.12, -0.71), Vector3(0.16, 0.2, 0.05), trim)
	if is_golden:
		Art.light(c, Vector3(0, 1.5, 0), Art.GOLD, 6.0, 1.5)
	return c


func open() -> void:
	if opened:
		return
	opened = true
	_open_t = 0.0
	Sfx.play("chest")
	var floor_num := Game.I.floor_num
	var front := -global_basis.z
	var p := global_position + front * 0.8
	var coins := 14 if golden else randi_range(4, 8)
	for i in coins:
		Pickup.spawn(Pickup.Kind.GOLD, p, randi_range(1, 3) + floor_num)
	if golden or randf() < 0.4:
		Pickup.spawn(Pickup.Kind.ARROWS, p, randi_range(6, 11))
	if golden:
		Pickup.spawn(Pickup.Kind.HEAL, p, 1)
	var r := (Loot.Rarity.GOLDEN if randf() < 0.6 else Loot.Rarity.RARE) if golden else Loot.roll_rarity(floor_num, 0.15)
	Game.I.drop_gear(p + front * 1.2, r)
	Fx.burst(global_position + Vector3.UP, Art.GOLD, 14, 5.0, 0.12, 1.5)


func _process(delta: float) -> void:
	if _open_t < 0.0 or _open_t > 0.4:
		return
	_open_t += delta
	lid.rotation_degrees.x = 110.0 * smoothstep(0.0, 1.0, _open_t / 0.4)
