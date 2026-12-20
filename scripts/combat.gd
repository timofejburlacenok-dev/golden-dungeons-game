class_name Combat
extends RefCounted
## Удары по площади. Все, кого можно ранить, состоят в группе "hittable"
## и имеют поля team, dead, hit_radius и метод take_damage().

const PLAYER := 0
const ENEMY := 1
const NEUTRAL := 2


static func hit(center: Vector3, radius: float, dmg: float, attacker: int, knock: float,
		dir := Vector3.ZERO, arc := 360.0, crit := false, on_hit := Callable()) -> int:
	var hits := 0
	for h in Game.I.get_tree().get_nodes_in_group("hittable"):
		if not is_instance_valid(h) or h.dead or h.team == attacker:
			continue
		if attacker == ENEMY and h.team == NEUTRAL:
			continue
		var to: Vector3 = h.global_position - center
		to.y = 0.0
		var d := to.length()
		if d > radius + float(h.hit_radius):
			continue
		if arc < 360.0 and d > 0.4 and rad_to_deg(dir.angle_to(to)) > arc * 0.5:
			continue
		if h.take_damage(dmg, center, knock, crit):
			hits += 1
			if on_hit.is_valid():
				on_hit.call(h)
	return hits


static func flat_dist(a: Vector3, b: Vector3) -> float:
	return Vector2(a.x - b.x, a.z - b.z).length()
