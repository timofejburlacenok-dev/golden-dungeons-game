class_name Art
extends RefCounted
## Вся графика собирается из примитивов в коде — ассеты не нужны.

const GOLD := Color(1.0, 0.76, 0.18)
const DARK_GOLD := Color(0.62, 0.43, 0.08)

static var BOX: BoxMesh
static var BALL: SphereMesh
static var CYL: CylinderMesh
static var FLASH: StandardMaterial3D
static var _cache := {}


static func init() -> void:
	if BOX != null:
		return
	BOX = BoxMesh.new()
	BALL = SphereMesh.new()
	BALL.radial_segments = 16
	BALL.rings = 8
	CYL = CylinderMesh.new()
	CYL.height = 1.0
	CYL.radial_segments = 24
	CYL.rings = 1
	FLASH = StandardMaterial3D.new()
	FLASH.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	FLASH.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	FLASH.albedo_color = Color(1, 1, 1, 0.85)


## Освещаемый материал (кэшируется).
static func mat(c: Color, metal := 0.0, rough := 0.85, emit := 0.0) -> StandardMaterial3D:
	var key := "%s|%.2f|%.2f|%.2f" % [c.to_html(), metal, rough, emit]
	if _cache.has(key):
		return _cache[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.metallic = metal
	m.roughness = rough
	if emit > 0.0:
		m.emission_enabled = true
		m.emission = c
		m.emission_energy_multiplier = emit
	_cache[key] = m
	return m


## Неосвещаемый полупрозрачный материал (новый экземпляр — можно менять альфу).
static func unlit(c: Color) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	m.albedo_color = c
	return m


static func part(parent: Node, mesh: Mesh, pos: Vector3, size: Vector3, m: Material, rot := Vector3.ZERO) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = m
	if m is BaseMaterial3D and (m as BaseMaterial3D).transparency != BaseMaterial3D.TRANSPARENCY_DISABLED:
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(mi)
	mi.position = pos
	mi.rotation_degrees = rot
	mi.scale = size
	return mi


static func box(parent: Node, pos: Vector3, size: Vector3, m: Material, rot := Vector3.ZERO) -> MeshInstance3D:
	return part(parent, BOX, pos, size, m, rot)


static func ball(parent: Node, pos: Vector3, size: Vector3, m: Material) -> MeshInstance3D:
	return part(parent, BALL, pos, size, m)


static func cyl(parent: Node, pos: Vector3, size: Vector3, m: Material, rot := Vector3.ZERO) -> MeshInstance3D:
	return part(parent, CYL, pos, size, m, rot)


static func pivot(parent: Node, pos: Vector3, node_name := "Pivot") -> Node3D:
	var n := Node3D.new()
	n.name = node_name
	parent.add_child(n)
	n.position = pos
	return n


static func light(parent: Node, pos: Vector3, c: Color, light_range: float, energy: float) -> OmniLight3D:
	var l := OmniLight3D.new()
	l.light_color = c
	l.omni_range = light_range
	l.light_energy = energy
	l.shadow_enabled = false
	parent.add_child(l)
	l.position = pos
	return l


## Угол поворота по Y, чтобы «перед» узла (-Z) смотрел в направлении dir.
static func yaw_of(dir: Vector3) -> float:
	return atan2(-dir.x, -dir.z)
