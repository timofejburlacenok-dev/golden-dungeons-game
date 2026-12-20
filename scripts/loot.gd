class_name Loot
extends RefCounted
## Оружие, броня, редкость, генерация добычи и модели снаряжения.

enum Rarity { COMMON, RARE, GOLDEN }
enum Kind { SWORD, AXE, DAGGERS, SPEAR, HAMMER }

const KIND_NAMES := ["меч", "секира", "кинжалы", "копьё", "молот"]
const KIND_GENDER := [0, 1, 3, 2, 0] # 0 м, 1 ж, 2 ср, 3 мн
const ARMOR_NAMES := ["кольчуга", "латы", "доспех", "кираса", "нагрудник"]
const ARMOR_GENDER := [1, 3, 0, 1, 0]
const PREFIX := [
	[["Железный", "Железная", "Железное", "Железные"], ["Старый", "Старая", "Старое", "Старые"], ["Стальной", "Стальная", "Стальное", "Стальные"]],
	[["Рунный", "Рунная", "Рунное", "Рунные"], ["Лунный", "Лунная", "Лунное", "Лунные"], ["Закалённый", "Закалённая", "Закалённое", "Закалённые"]],
	[["Золотой", "Золотая", "Золотое", "Золотые"], ["Солнечный", "Солнечная", "Солнечное", "Солнечные"], ["Королевский", "Королевская", "Королевское", "Королевские"]],
]


class WeaponData:
	var base_name := ""
	var kind := 0
	var rarity := 0
	var damage := 10.0
	var interval := 0.4
	var reach := 2.3
	var arc := 120.0
	var knock := 4.0
	var lifesteal := 0.0
	var crit := 0.0
	var upgrades := 0

	func dmg() -> float:
		return damage * (1.0 + 0.1 * upgrades)

	func title() -> String:
		return base_name + (" +%d" % upgrades if upgrades > 0 else "")


class ArmorData:
	var title := ""
	var rarity := 0
	var hp := 0.0
	var reduction := 0.0
	var speed := 0.0
	var color := Color.WHITE


static func rarity_color(r: int) -> Color:
	if r == Rarity.GOLDEN: return Art.GOLD
	if r == Rarity.RARE: return Color(0.35, 0.75, 1.0)
	return Color(0.85, 0.85, 0.85)


static func rarity_name(r: int) -> String:
	if r == Rarity.GOLDEN: return "Золотое"
	if r == Rarity.RARE: return "Редкое"
	return "Обычное"


static func _rarity_mul(r: int) -> float:
	if r == Rarity.GOLDEN: return 1.6
	if r == Rarity.RARE: return 1.25
	return 1.0


static func roll_rarity(floor_num: int, bonus: float) -> int:
	var g := 0.02 + 0.015 * floor_num + bonus * 0.5
	var r := 0.2 + 0.05 * floor_num + bonus
	var v := randf()
	if v < g: return Rarity.GOLDEN
	if v < g + r: return Rarity.RARE
	return Rarity.COMMON


static func _base(k: int) -> WeaponData:
	var w := WeaponData.new()
	w.kind = k
	match k:
		Kind.AXE:
			w.damage = 20.0; w.interval = 0.7; w.reach = 2.5; w.arc = 140.0; w.knock = 7.0
		Kind.DAGGERS:
			w.damage = 7.0; w.interval = 0.24; w.reach = 1.9; w.arc = 100.0; w.knock = 2.0
		Kind.SPEAR:
			w.damage = 13.0; w.interval = 0.5; w.reach = 3.4; w.arc = 55.0; w.knock = 5.0
		Kind.HAMMER:
			w.damage = 28.0; w.interval = 0.95; w.reach = 2.7; w.arc = 180.0; w.knock = 11.0
		_:
			w.damage = 12.0; w.interval = 0.42; w.reach = 2.3; w.arc = 120.0; w.knock = 4.0
	return w


static func starter_weapon() -> WeaponData:
	var w := _base(Kind.SWORD)
	w.damage = 10.0
	w.base_name = "Старый меч"
	return w


static func starter_armor() -> ArmorData:
	var a := ArmorData.new()
	a.title = "Потёртая куртка"
	a.color = Color(0.45, 0.32, 0.22)
	return a


static func weapon(floor_num: int, r: int) -> WeaponData:
	var k := randi_range(0, 4)
	var w := _base(k)
	w.rarity = r
	w.damage *= (1.0 + 0.2 * (floor_num - 1)) * _rarity_mul(r) * randf_range(0.92, 1.08)
	if r == Rarity.GOLDEN:
		w.lifesteal = 0.05
		w.crit = 0.1
	elif r == Rarity.RARE:
		w.crit = 0.05
	var pf: Array = PREFIX[r][randi_range(0, 2)]
	w.base_name = "%s %s" % [pf[KIND_GENDER[k]], KIND_NAMES[k]]
	return w


static func armor(floor_num: int, r: int) -> ArmorData:
	var k := randi_range(0, ARMOR_NAMES.size() - 1)
	var s := 1.0 + 0.25 * (floor_num - 1)
	var a := ArmorData.new()
	a.rarity = r
	match r:
		Rarity.GOLDEN:
			a.hp = randf_range(50, 70) * s; a.reduction = randf_range(0.2, 0.28); a.speed = 0.08; a.color = Art.GOLD
		Rarity.RARE:
			a.hp = randf_range(30, 45) * s; a.reduction = randf_range(0.12, 0.18); a.speed = 0.03; a.color = Color(0.3, 0.5, 0.8)
		_:
			a.hp = randf_range(15, 25) * s; a.reduction = randf_range(0.05, 0.1); a.color = Color(0.55, 0.55, 0.6)
	a.reduction = minf(0.6, a.reduction + 0.01 * floor_num)
	var pf: Array = PREFIX[r][randi_range(0, 2)]
	a.title = "%s %s" % [pf[ARMOR_GENDER[k]], ARMOR_NAMES[k]]
	return a


# ---------- Модели ----------

static func metal(r: int) -> StandardMaterial3D:
	if r == Rarity.GOLDEN: return Art.mat(Art.GOLD, 0.85, 0.3, 0.8)
	if r == Rarity.RARE: return Art.mat(Color(0.55, 0.8, 1.0), 0.8, 0.3, 0.5)
	return Art.mat(Color(0.7, 0.72, 0.76), 0.8, 0.45)


## Оружие строится вдоль оси -Z (вперёд) от точки хвата.
static func build_weapon(p: Node3D, kind: int, r: int) -> void:
	var m := metal(r)
	var wood := Art.mat(Color(0.4, 0.26, 0.14))
	var trim := Art.mat(Color(0.35, 0.3, 0.25)) if r == Rarity.COMMON else Art.mat(Art.GOLD, 0.8, 0.4, 0.4)
	match kind:
		Kind.SWORD:
			Art.box(p, Vector3(0, 0, -0.1), Vector3(0.08, 0.08, 0.3), wood)
			Art.box(p, Vector3(0, 0, -0.27), Vector3(0.42, 0.08, 0.08), trim)
			Art.box(p, Vector3(0, 0, -0.85), Vector3(0.13, 0.04, 1.1), m)
		Kind.AXE:
			Art.box(p, Vector3(0, 0, -0.55), Vector3(0.08, 0.08, 1.3), wood)
			Art.box(p, Vector3(0.2, 0, -1.05), Vector3(0.45, 0.06, 0.42), m)
			Art.box(p, Vector3(-0.08, 0, -1.05), Vector3(0.12, 0.1, 0.2), trim)
		Kind.DAGGERS:
			Art.box(p, Vector3(0, 0, -0.06), Vector3(0.07, 0.07, 0.2), wood)
			Art.box(p, Vector3(0, 0, -0.18), Vector3(0.22, 0.06, 0.05), trim)
			Art.box(p, Vector3(0, 0, -0.45), Vector3(0.09, 0.03, 0.5), m)
		Kind.SPEAR:
			Art.box(p, Vector3(0, 0, -0.7), Vector3(0.06, 0.06, 2.0), wood)
			Art.box(p, Vector3(0, 0, -1.82), Vector3(0.18, 0.04, 0.18), m, Vector3(0, 45, 0))
			Art.box(p, Vector3(0, 0, -1.62), Vector3(0.1, 0.1, 0.1), trim)
		Kind.HAMMER:
			Art.box(p, Vector3(0, 0, -0.5), Vector3(0.09, 0.09, 1.15), wood)
			Art.box(p, Vector3(0, 0, -1.1), Vector3(0.55, 0.42, 0.36), m)
			Art.box(p, Vector3(0, 0, -1.1), Vector3(0.6, 0.1, 0.4), trim)


static func armor_material(a: ArmorData) -> StandardMaterial3D:
	var common := a.rarity == Rarity.COMMON
	return Art.mat(a.color, 0.2 if common else 0.8, 0.8 if common else 0.35, 0.3 if a.rarity == Rarity.GOLDEN else 0.0)


static func build_armor(p: Node3D, a: ArmorData) -> void:
	var m := armor_material(a)
	Art.box(p, Vector3.ZERO, Vector3(0.6, 0.6, 0.35), m)
	Art.box(p, Vector3(-0.38, 0.2, 0), Vector3(0.26, 0.16, 0.3), m)
	Art.box(p, Vector3(0.38, 0.2, 0), Vector3(0.26, 0.16, 0.3), m)
	Art.box(p, Vector3(0, -0.26, 0), Vector3(0.62, 0.1, 0.37), metal(a.rarity))
