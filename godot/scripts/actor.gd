class_name Actor
extends CharacterBody3D
## Общая основа героя и врагов: здоровье, движение, отбрасывание, вспышка при ударе.

signal damaged(amount: float, source: Vector3)
signal died

var team := Combat.ENEMY
var max_hp := 10.0
var hp := 10.0
var armor := 0.0
var hit_radius := 0.5
var body_height := 1.6
var dead := false
var invulnerable := false
var invuln_until := 0.0
var knock := Vector3.ZERO
var knock_resist := 0.0
var model: Node3D

var _flash_t := 0.0
var _meshes: Array = []


func setup_body(radius: float, height: float, layer: int, mask: int) -> void:
	hit_radius = radius
	body_height = height
	var cs := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = radius
	cap.height = maxf(height, radius * 2.0 + 0.01)
	cs.shape = cap
	add_child(cs)
	cs.position = Vector3(0, height * 0.5, 0)
	motion_mode = CharacterBody3D.MOTION_MODE_FLOATING
	collision_layer = layer
	collision_mask = mask
	add_to_group("hittable")


func motor(vel: Vector3, delta: float) -> void:
	knock *= exp(-9.0 * delta)
	velocity = Vector3(vel.x + knock.x, 0.0, vel.z + knock.z)
	move_and_slide()
	position.y = 0.0


func apply_knock(dir: Vector3, force: float) -> void:
	dir.y = 0.0
	knock += dir.normalized() * force * (1.0 - knock_resist)


func teleport(p: Vector3) -> void:
	global_position = Vector3(p.x, 0.0, p.z)
	knock = Vector3.ZERO


func now() -> float:
	return Time.get_ticks_msec() / 1000.0


func take_damage(amount: float, source: Vector3, knockback := 0.0, crit := false) -> bool:
	if dead or invulnerable or now() < invuln_until:
		return false
	var final := amount * (1.0 - armor)
	hp -= final
	if knockback > 0.0:
		var d := global_position - source
		d.y = 0.0
		if d.length_squared() < 0.001:
			d = global_basis.z
		apply_knock(d.normalized(), knockback)
	var p := global_position + Vector3.UP * (body_height + 0.3)
	if team == Combat.PLAYER:
		Hud.popup(p, str(ceili(final)), Color(1, 0.3, 0.25), 1.1)
	elif crit:
		Hud.popup(p, str(roundi(final)) + "!", Art.GOLD, 1.5)
	else:
		Hud.popup(p, str(roundi(final)), Color.WHITE, 1.0)
	flash()
	damaged.emit(final, source)
	if hp <= 0.0:
		kill()
	return true


func kill() -> void:
	if dead:
		return
	hp = 0.0
	dead = true
	remove_from_group("hittable")
	died.emit()


func heal(amount: float, popup := true) -> void:
	if dead or amount <= 0.0:
		return
	var before := hp
	hp = minf(max_hp, hp + amount)
	if popup and hp - before >= 1.0:
		Hud.popup(global_position + Vector3.UP * 2.2, "+" + str(roundi(hp - before)), Color(0.4, 1, 0.4), 1.0)


func cache_meshes() -> void:
	_meshes = model.find_children("*", "MeshInstance3D", true, false) if model else []


func flash() -> void:
	for mi in _meshes:
		if is_instance_valid(mi):
			mi.material_overlay = Art.FLASH
	_flash_t = 0.08


func _process(delta: float) -> void:
	if _flash_t <= 0.0:
		return
	_flash_t -= delta
	if _flash_t <= 0.0:
		for mi in _meshes:
			if is_instance_valid(mi):
				mi.material_overlay = null
