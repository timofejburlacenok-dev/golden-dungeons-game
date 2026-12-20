class_name GearPickup
extends Node3D
## Снаряжение на полу: E — взять или надеть.

var weapon: Loot.WeaponData
var armor: Loot.ArmorData
var visual: Node3D
var t := 0.0


func rarity() -> int:
	return weapon.rarity if weapon != null else armor.rarity


static func spawn(pos: Vector3, w: Loot.WeaponData, a: Loot.ArmorData) -> GearPickup:
	var g := GearPickup.new()
	g.weapon = w
	g.armor = a
	g.add_to_group("gear")
	Fx.root().add_child(g)
	g.position = Vector3(pos.x, 0, pos.z)
	g.visual = Art.pivot(g, Vector3(0, 1, 0), "Visual")
	if w != null:
		var holder := Art.pivot(g.visual, Vector3(0, -0.6, 0), "Holder")
		holder.rotation_degrees = Vector3(90, 0, 0)
		Loot.build_weapon(holder, w.kind, w.rarity)
	else:
		Loot.build_armor(g.visual, a)
	var rc := Loot.rarity_color(g.rarity())
	Art.cyl(g, Vector3(0, 2, 0), Vector3(0.3, 4, 0.3), Art.unlit(Color(rc.r, rc.g, rc.b, 0.18)))
	Art.cyl(g, Vector3(0, 0.04, 0), Vector3(1.3, 0.005, 1.3), Art.unlit(Color(rc.r, rc.g, rc.b, 0.35)))
	if g.rarity() != Loot.Rarity.COMMON:
		Art.light(g, Vector3(0, 1.5, 0), rc, 5.0, 1.2)
	return g


func _process(delta: float) -> void:
	t += delta
	visual.rotation.y = t * 1.6
	visual.position.y = 1.0 + sin(t * 2.0) * 0.1
