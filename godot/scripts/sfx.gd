class_name Sfx
extends Node
## Процедурные звуки: синтезируются при запуске, аудиофайлы не нужны.

const RATE := 22050
const SOUNDS := [["swing", 0.18], ["hit", 0.16], ["hurt", 0.25], ["coin", 0.2], ["bow", 0.16], ["boom", 0.7],
	["level", 0.62], ["magic", 0.45], ["chest", 0.6], ["death", 0.4], ["portal", 1.1], ["dodge", 0.16],
	["zap", 0.16], ["break", 0.22], ["equip", 0.25]]

static var I: Sfx
var clips := {}
var pool: Array[AudioStreamPlayer] = []
var next_player := 0
var volume := 0.55


func _ready() -> void:
	I = self
	process_mode = Node.PROCESS_MODE_ALWAYS
	for i in 12:
		var p := AudioStreamPlayer.new()
		add_child(p)
		pool.append(p)
	for s in SOUNDS:
		clips[s[0]] = _to_wav(_gen(s[0], s[1]))


static func play(sound: String, vol := 1.0, pitch_var := 0.08) -> void:
	if I == null or not I.clips.has(sound):
		return
	var p: AudioStreamPlayer = I.pool[I.next_player]
	I.next_player = (I.next_player + 1) % I.pool.size()
	p.stream = I.clips[sound]
	p.pitch_scale = 1.0 + randf_range(-pitch_var, pitch_var)
	p.volume_db = linear_to_db(maxf(vol * I.volume, 0.0001))
	p.play()


func _to_wav(samples: PackedFloat32Array) -> AudioStreamWAV:
	var bytes := PackedByteArray()
	bytes.resize(samples.size() * 2)
	for i in samples.size():
		bytes.encode_s16(i * 2, int(clampf(samples[i], -1.0, 1.0) * 32000.0))
	var w := AudioStreamWAV.new()
	w.format = AudioStreamWAV.FORMAT_16_BITS
	w.mix_rate = RATE
	w.stereo = false
	w.data = bytes
	return w


func _gen(kind: String, dur: float) -> PackedFloat32Array:
	var n := int(ceil(dur * RATE))
	var out := PackedFloat32Array()
	out.resize(n)
	var rng := RandomNumberGenerator.new()
	rng.seed = 7
	var lp := 0.0
	var ph := 0.0
	var notes := [523.0, 659.0, 784.0, 1047.0]
	for i in n:
		var t := float(i) / RATE
		var nz := rng.randf_range(-1.0, 1.0)
		var v := 0.0
		match kind:
			"swing":
				lp += (nz - lp) * 0.3
				v = lp * sin(PI * t / dur) * 0.8
			"hit":
				ph += (140.0 - t * 500.0) / RATE
				v = sin(ph * TAU) * exp(-t * 22.0) * 0.9 + nz * exp(-t * 45.0) * 0.45
			"hurt":
				ph += (230.0 - t * 420.0) / RATE
				v = (fposmod(ph, 1.0) * 2.0 - 1.0) * exp(-t * 9.0) * 0.4
			"coin":
				var f := 988.0 if t < 0.06 else 1319.0
				v = signf(sin(t * f * TAU)) * 0.16 * exp(-t * 11.0)
			"bow":
				ph += (750.0 - t * 3000.0) / RATE
				v = sin(ph * TAU) * exp(-t * 18.0) * 0.5 + nz * exp(-t * 60.0) * 0.2
			"boom":
				lp += (nz - lp) * 0.07
				v = lp * exp(-t * 5.0) * 2.4 + sin(t * 55.0 * TAU) * exp(-t * 7.0) * 0.6
			"level":
				var k := mini(3, int(t / 0.13))
				v = signf(sin(t * float(notes[k]) * TAU)) * 0.13 * exp(-(t - k * 0.13) * 6.0)
			"magic":
				ph += (320.0 + t * 1900.0 + sin(t * 60.0) * 40.0) / RATE
				v = sin(ph * TAU) * 0.3 * (1.0 - t / dur)
			"chest":
				v = sin(t * 1568.0 * TAU) * exp(-t * 6.0) * 0.25 + nz * exp(-t * 40.0) * 0.2
				if t > 0.1:
					v += sin(t * 2093.0 * TAU) * exp(-(t - 0.1) * 5.0) * 0.2
			"death":
				ph += (320.0 - t * 560.0) / RATE
				v = (fposmod(ph, 1.0) * 2.0 - 1.0) * exp(-t * 5.0) * 0.28
			"portal":
				var s := sin(t * 220.0 * TAU) + sin(t * 330.0 * TAU) * 0.7 + sin(t * 440.0 * TAU) * 0.5
				v = s * 0.12 * (0.6 + 0.4 * sin(t * 18.0)) * minf(1.0, (dur - t) * 3.0) * minf(1.0, t * 10.0)
			"dodge":
				lp += (nz - lp) * 0.55
				v = lp * sin(PI * t / dur) * 0.45
			"zap":
				ph += (950.0 - t * 3800.0) / RATE
				v = signf(sin(ph * TAU)) * 0.12 * exp(-t * 12.0)
			"break":
				v = nz * exp(-t * 18.0) * (0.5 + 0.5 * signf(sin(t * 90.0))) * 0.6
			"equip":
				var f2 := 440.0 if t < 0.08 else 660.0
				v = sin(t * f2 * TAU) * 0.3 * exp(-t * 8.0) + nz * exp(-t * 50.0) * 0.15
		out[i] = v
	return out
