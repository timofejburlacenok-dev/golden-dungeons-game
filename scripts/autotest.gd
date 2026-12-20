extends Node
## Автоматическая проверка: бот проходит игру по сценарию и сохраняет снимки экрана.
## Запуск: godot --path . -- --autotest   (снимки в папку из переменной AT_SHOTS)

var mode := "idle"       # idle | fight | boss
var heal_cheat := true
var t := 0.0
var shots_dir := ""
var fails: Array[String] = []


func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	shots_dir = OS.get_environment("AT_SHOTS")
	_run()


func _log(s: String) -> void:
	print("[AT] ", s)


func _check(cond: bool, what: String) -> void:
	if cond:
		_log("OK   " + what)
	else:
		_log("FAIL " + what)
		fails.append(what)


func _wait(sec: float) -> void:
	await get_tree().create_timer(sec, true).timeout


func _shot(id: String) -> void:
	if shots_dir == "" or DisplayServer.get_name() == "headless":
		return
	await RenderingServer.frame_post_draw
	var img := get_viewport().get_texture().get_image()
	if img != null:
		img.save_png(shots_dir.path_join(id + ".png"))
		_log("shot " + id)


func _player() -> Player:
	return Player.I


func _press(key, frames := 2) -> void:
	Inp.bot_keys[key] = true
	for i in frames:
		await get_tree().physics_frame
	Inp.bot_keys.erase(key)
	await get_tree().physics_frame


func _boss() -> Enemy:
	for e in Game.I.enemies:
		if e.is_boss and not e.dead:
			return e
	return null


func _gone(e) -> bool:
	return not is_instance_valid(e) or e.dead


func _run() -> void:
	var g := Game.I
	await _wait(1.5)
	_check(g.state == Game.State.TITLE, "титульный экран")
	await _shot("01_title")
	if OS.get_environment("AT_QUICK") != "":
		get_tree().quit()
		return

	g.start_run()
	Inp.bot_active = true
	await _wait(0.5)
	_check(g.state == Game.State.PLAYING and _player() != null, "старт похода")
	_check(g.enemies.size() > 0, "враги на этаже: %d" % g.enemies.size())

	# Сундук на первом этаже.
	var chests := get_tree().get_nodes_in_group("chest")
	if chests.size() > 0:
		var c: Chest = chests[0]
		_player().teleport(c.global_position + Vector3(1.2, 0, 0))
		await _wait(0.2)
		await _press(KEY_E)
		await _wait(0.6)
		_check(c.opened, "сундук открыт клавишей E")
		var gear := get_tree().get_nodes_in_group("gear")
		_check(gear.size() > 0, "из сундука выпало снаряжение")
		if gear.size() > 0:
			var old_title: String = _player().weapon.title() + _player().armor_data.title
			_player().teleport(gear[0].global_position)
			await _wait(0.6)
			await _press(KEY_E)
			await _wait(0.2)
			_check(_player().weapon.title() + _player().armor_data.title != old_title, "снаряжение надето")
		await _shot("02_chest")

	# Бой с обычными врагами.
	mode = "fight"
	var kills0 := _player().kills
	await _wait(5.0)
	await _shot("03_combat")
	await _wait(10.0)
	_check(_player().kills > kills0, "бот убивает врагов: %d" % (_player().kills - kills0))
	_check(_player().level >= 1 and _player().xp >= 0.0, "опыт: ур. %d" % _player().level)

	# Босс первого этажа.
	var boss := _boss()
	_check(boss != null and boss.kind == Enemy.Kind.GUARDIAN, "страж на этаже 1")
	if boss != null:
		var d := g.dungeon
		_player().teleport(d.to_world(d.center(d.boss_room)) + Vector3(5, 0, 5))
		mode = "boss"
		await _wait(1.0)
		_check(g.active_boss == boss and boss.boss_active, "босс активирован при входе в зал")
		await _wait(6.0)
		await _shot("04_boss")
		_player().weapon.damage = 300.0
		for i in 200:
			if _gone(boss):
				break
			await _wait(0.1)
		_check(_gone(boss), "страж повержен")
		await _wait(0.5)
		_check(g.portal_open, "портал открыт")
		mode = "idle"
		await _wait(0.8)
		await _shot("05_portal")
		var portals := g.level_root.find_children("*", "Node3D", false, false).filter(func(n): return n is WorldObjects.Portal)
		_check(portals.size() == 1, "узел портала существует")
		if portals.size() > 0:
			_player().teleport(portals[0].global_position)
			await _wait(1.6)
	_check(g.floor_num == 2, "переход на этаж 2 (этаж %d)" % g.floor_num)
	_check(WorldObjects.Shrine.current != null, "алтарь заточки на этаже 2")
	if WorldObjects.Shrine.current != null:
		_player().gold = 500
		var up0: int = _player().weapon.upgrades
		_player().teleport(WorldObjects.Shrine.current.global_position + Vector3(1.6, 0, 0))
		await _wait(0.3)
		await _press(KEY_E)
		_check(_player().weapon.upgrades == up0 + 1, "заточка оружия на алтаре")
	await _wait(1.0)
	await _shot("06_floor2")
	Inp.bot_keys[KEY_TAB] = true
	await _wait(0.3)
	await _shot("07_map")
	Inp.bot_keys.erase(KEY_TAB)

	# Пауза.
	await _press(KEY_ESCAPE)
	await _wait(0.3)
	_check(g.state == Game.State.PAUSED and get_tree().paused, "пауза по Esc")
	await _shot("08_pause")
	await _press(KEY_ESCAPE)
	await _wait(0.2)
	_check(g.state == Game.State.PLAYING and not get_tree().paused, "снятие паузы")

	# Этаж 5 и Золотой Король.
	g.floor_num = 4
	g.next_floor()
	await _wait(0.5)
	_check(g.floor_num == 5, "этаж 5")
	boss = _boss()
	_check(boss != null and boss.kind == Enemy.Kind.KING, "Золотой Король на этаже 5")
	if boss != null:
		var d2 := g.dungeon
		_player().weapon.damage = 12.0
		_player().teleport(d2.to_world(d2.center(d2.boss_room)) + Vector3(6, 0, 4))
		mode = "boss"
		await _wait(9.0)
		await _shot("09_king")
		boss.hp = boss.max_hp * 0.45
		await _wait(4.0)
		_check(boss.enraged, "ярость короля ниже 50%")
		await _shot("10_king_rage")
		_player().weapon.damage = 500.0
		for i in 300:
			if _gone(boss):
				break
			await _wait(0.1)
		_check(_gone(boss), "Золотой Король повержен")
		mode = "idle"
		await _wait(3.2)
		_check(g.state == Game.State.VICTORY, "экран победы")
		await _shot("11_victory")
		g.continue_endless()
		await _wait(0.5)
		_check(g.portal_open and g.endless, "бесконечный режим, портал")
		var portals2 := g.level_root.find_children("*", "Node3D", false, false).filter(func(n): return n is WorldObjects.Portal)
		if portals2.size() > 0:
			_player().teleport(portals2[0].global_position)
			await _wait(1.6)
		_check(g.floor_num == 6, "Бездна 1 (этаж %d)" % g.floor_num)
		await _wait(1.0)
		await _shot("12_abyss")

	# Смерть героя.
	heal_cheat = false
	mode = "idle"
	_player().invuln_until = 0.0
	_player().take_damage(99999.0, _player().global_position + Vector3.FORWARD)
	await _wait(2.2)
	_check(g.state == Game.State.DEAD, "экран смерти")
	await _shot("13_dead")
	g.start_run()
	heal_cheat = true
	await _wait(0.5)
	_check(g.state == Game.State.PLAYING and g.floor_num == 1 and _player() != null and not _player().dead, "новый поход после смерти")
	mode = "fight"
	await _wait(4.0)
	g.go_to_title()
	Inp.bot_active = false
	await _wait(0.5)
	_check(g.state == Game.State.TITLE, "возврат в меню")
	_log("DONE fails=%d %s" % [fails.size(), str(fails)])
	get_tree().quit(1 if fails.size() > 0 else 0)


func _physics_process(delta: float) -> void:
	t += delta
	var p := _player()
	if p == null or Game.I.state != Game.State.PLAYING:
		Inp.bot_move = Vector3.ZERO
		return
	if heal_cheat and not p.dead:
		p.hp = maxf(p.hp, p.max_hp * 0.6)
	if mode == "idle":
		Inp.bot_move = Vector3.ZERO
		Inp.bot_keys.erase("lmb")
		Inp.bot_keys.erase("rmb")
		return
	var target: Enemy = null
	var best := 1e9
	for e in Game.I.enemies:
		if e.dead or (mode == "fight" and e.is_boss):
			continue
		var d := Combat.flat_dist(e.global_position, p.global_position)
		if d < best:
			best = d
			target = e
	if target == null:
		Inp.bot_move = Vector3.ZERO
		Inp.bot_keys.erase("lmb")
		return
	if mode == "fight" and best > 14.0 and fmod(t, 2.0) < delta:
		p.teleport(target.global_position + (p.global_position - target.global_position).normalized() * 6.0)
	var to := target.global_position - p.global_position
	to.y = 0.0
	Inp.bot_aim = target.global_position + Vector3.UP * 0.9
	var cycle := fmod(t, 6.0)
	var bow := cycle > 4.0 and cycle < 5.4
	Inp.bot_keys["rmb"] = bow
	Inp.bot_keys["lmb"] = not bow and best < 3.5
	var want := 1.6 if not bow else 6.0
	Inp.bot_move = to.normalized() if best > want else (Vector3.ZERO if best > want - 1.0 else -to.normalized() * 0.5)
	var period := int(t * 10.0) % 70
	Inp.bot_keys[KEY_1] = period == 5
	Inp.bot_keys[KEY_2] = period == 25
	Inp.bot_keys[KEY_3] = period == 45
	Inp.bot_keys[KEY_Q] = period == 60
	Inp.bot_keys[KEY_SPACE] = period == 15 or period == 35
