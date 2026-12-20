class_name Projectile
extends Node3D
## Стрелы героя и магические сгустки врагов.

var team := Combat.PLAYER
var velocity := Vector3.ZERO
var damage := 10.0
var knock := 3.0
var life := 3.0
var radius := 0.3
var pierce := false
var color := Color.WHITE
var _already := {}


static func spawn(pos: Vector3, dir: Vector3, speed: float, dmg: float, team_id: int, col: Color,
		arrow: bool, pierce_through := false, knock_force := 3.0) -> Projectile:
	dir.y = 0.0
	dir = dir.normalized()
	var p := Projectile.new()
	p.team = team_id
	p.velocity = dir * speed
	p.damage = dmg
	p.pierce = pierce_through
	p.knock = knock_force
	p.color = col
	Fx.root().add_child(p)
	p.position = pos
	p.rotation.y = Art.yaw_of(dir)
	if arrow:
		Art.box(p, Vector3.ZERO, Vector3(0.06, 0.06, 0.75), Art.mat(col, 0.3, 0.6, 1.5 if pierce_through else 0.0))
		Art.box(p, Vector3(0, 0, -0.42), Vector3(0.12, 0.12, 0.16), Art.mat(Color(0.75, 0.75, 0.8), 0.8, 0.4), Vector3(0, 0, 45))
		Art.box(p, Vector3(0, 0, 0.33), Vector3(0.18, 0.02, 0.14), Art.mat(Color.WHITE))
		p.radius = 0.35
	else:
		Art.ball(p, Vector3.ZERO, Vector3.ONE * 0.42, Art.mat(col, 0.0, 1.0, 3.0))
		Art.ball(p, Vector3.ZERO, Vector3.ONE * 0.22, Art.mat(Color.WHITE, 0.0, 1.0, 2.5))
		p.life = 4.0
	return p


func _physics_process(delta: float) -> void:
	position += velocity * delta
	life -= delta
	if team != Combat.PLAYER:
		rotate_object_local(Vector3.FORWARD, 7.0 * delta)
	var dun := Game.I.dungeon
	if life <= 0.0 or not dun.is_walk_world(global_position):
		Fx.burst(global_position, color, 5, 3.0, 0.1, 1.0)
		queue_free()
		return
	for h in get_tree().get_nodes_in_group("hittable"):
		if not is_instance_valid(h) or h.dead or h.team == team:
			continue
		if team == Combat.ENEMY and h.team == Combat.NEUTRAL:
			continue
		if _already.has(h.get_instance_id()):
			continue
		if Combat.flat_dist(h.global_position, global_position) > radius + float(h.hit_radius):
			continue
		if not h.take_damage(damage, global_position - velocity.normalized(), knock):
			continue
		_already[h.get_instance_id()] = true
		Sfx.play("hit", 0.5, 0.2)
		Fx.burst(global_position, color, 4, 3.0, 0.1, 1.0)
		if not pierce:
			queue_free()
			return
