class_name CameraRig
extends Camera3D
## Изометрическая камера: следует за героем, трясётся от ударов, кружит на титульном экране.

static var I: CameraRig

var yaw := 45.0
var pitch := 52.0
var dist := 21.0
var focus := Vector3.ZERO
var target := Vector3.ZERO
var orbit := false
var _shake := 0.0


func _ready() -> void:
	I = self
	fov = 40.0
	near = 0.5
	far = 120.0
	current = true
	process_mode = Node.PROCESS_MODE_ALWAYS


func _exit_tree() -> void:
	if I == self:
		I = null


static func shake(amount: float) -> void:
	if I != null:
		I._shake = minf(0.6, maxf(I._shake, amount))


func snap(p: Vector3) -> void:
	target = p
	focus = p
	_apply(0.0)


func _process(delta: float) -> void:
	if orbit:
		yaw += delta * 6.0
	elif Player.I != null:
		target = Player.I.global_position
	focus = focus.lerp(target, 1.0 - exp(-8.0 * delta)) if not orbit else target
	if not get_tree().paused:
		_shake = maxf(0.0, _shake - delta * 1.8)
	_apply(_shake)


func _apply(sh: float) -> void:
	var y := deg_to_rad(yaw)
	var p := deg_to_rad(pitch)
	var off := Vector3(sin(y) * cos(p), sin(p), cos(y) * cos(p)) * dist
	var jitter := Vector3.ZERO
	if sh > 0.0:
		var s := sh * sh * 1.2
		jitter = Vector3(randf_range(-s, s), randf_range(-s, s), randf_range(-s, s))
	global_position = focus + off + jitter
	look_at(focus + Vector3.UP * 0.5 + jitter, Vector3.UP)
