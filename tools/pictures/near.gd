extends SceneTree
# Development only: every model from as near as a player can come, once with the pictures of another folder and once with those of today. tools/pictures/near.sh calls it.
# The shader does what those of the units and buildings do with a picture: paint gets the colour of the side, and that step makes small changes larger.
const PAINT := """
shader_type spatial;
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;
uniform vec3 team = vec3(0.05, 0.22, 0.75);
void fragment() {
	vec4 colour = texture(colour_map, UV), detail = texture(detail_map, UV);
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	float pale = smoothstep(0.045, 0.075, min(min(colour.r, colour.g), colour.b));
	pale *= 1.0 - smoothstep(0.45, 0.66, (colour.r - colour.b) / max(colour.r, 0.01));
	ALBEDO = mix(colour.rgb, team * (0.06 + 1.34 * min(bright, 1.0)) + 0.3 * colour.rgb, pale * 0.7);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = clamp(detail.b, 0.25, 1.0);
	METALLIC = detail.a * 0.8;
	EMISSION = colour.rgb * colour.a * 2.2;
}
"""
# Metres from the face to the eye. 3.2: as far as the wheel goes in the photo mode. In the armoury 3.2 m are counted from the middle of a piece, so 1.6 for a small one.
var near := float(OS.get_environment("NEAR")) if OS.has_environment("NEAR") else 3.2

func picture(game: String, file: String) -> Texture2D:
	var known := ConfigFile.new()
	if known.load(game + "/" + file + ".import") != OK: return null
	var made := CompressedTexture2D.new()
	var path: String = known.get_value("remap", "path.bptc", known.get_value("remap", "path", ""))
	return made if made.load(game + "/" + path.trim_prefix("res://")) == OK else null

func _init() -> void:
	var words := OS.get_cmdline_user_args() # FOLDER OTHER_GAME SHARE/OF [PART_OF_A_NAME]
	var share := words[2].split("/")
	var here := OS.get_environment("NOW") if OS.has_environment("NOW") else ProjectSettings.globalize_path("res://").trim_suffix("/")
	var names: Array[String] = []
	for kind in ["units", "buildings", "scenery"]:
		for file in ResourceLoader.list_directory("res://assets/" + kind):
			if file.ends_with(".glb") and ResourceLoader.exists("res://assets/%s/%s_colour.webp" % [kind, file.get_basename()]): names.append("assets/%s/%s" % [kind, file.get_basename()])
	var world := Node3D.new()
	root.add_child(world)
	var sky := Environment.new()
	sky.background_mode = Environment.BG_COLOR
	sky.background_color = Color(0.35, 0.42, 0.5)
	sky.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	sky.ambient_light_color = Color(0.62, 0.7, 0.8)
	sky.ambient_light_energy = 0.55
	sky.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	var air := WorldEnvironment.new()
	air.environment = sky
	world.add_child(air)
	var sun := DirectionalLight3D.new()
	sun.light_energy = 1.5
	world.add_child(sun)
	var eye := Camera3D.new()
	eye.fov = 45
	eye.near = 0.05
	world.add_child(eye)
	var body := MeshInstance3D.new()
	world.add_child(body)
	var shader := Shader.new()
	shader.code = PAINT
	var paint := ShaderMaterial.new()
	paint.shader = shader
	body.material_override = paint
	for n in names.size():
		if n % int(share[1]) != int(share[0]) or (words.size() > 3 and not words[3] in names[n]): continue
		var name := names[n]
		if not FileAccess.file_exists(here + "/" + name + "_colour.webp"): continue
		var scene: Node = load("res://" + name + ".glb").instantiate()
		var mesh: Mesh = null
		for part in scene.find_children("*", "MeshInstance3D", true, false):
			if mesh == null or part.name.ends_with("0"): mesh = part.mesh
		scene.free()
		body.mesh = mesh
		var data := mesh.surface_get_arrays(0)
		var points: PackedVector3Array = data[Mesh.ARRAY_VERTEX]
		var corners: PackedInt32Array = data[Mesh.ARRAY_INDEX]
		var luck := RandomNumberGenerator.new()
		luck.seed = hash(name)
		var before := [picture(words[1], name + "_colour.webp"), picture(words[1], name + "_detail.webp")]
		var now := [picture(here, name + "_colour.webp"), picture(here, name + "_detail.webp")]
		for view in 4:
			if view < 3: # a face that is not small, a little from the side
				var best := 0.0
				var middle := Vector3.ZERO
				var out := Vector3.UP
				for attempt in 40:
					var c := luck.randi_range(0, corners.size() / 3 - 1) * 3
					var a := points[corners[c]]
					var cross := (points[corners[c + 2]] - a).cross(points[corners[c + 1]] - a)
					if cross.length() > best and cross.y > -0.3 * cross.length():
						best = cross.length()
						middle = (a + points[corners[c + 1]] + points[corners[c + 2]]) / 3
						out = cross.normalized()
				var side := out.cross(Vector3.UP if absf(out.y) < 0.9 else Vector3.RIGHT).normalized()
				eye.position = middle + (out + side * 0.6).normalized() * near
				eye.look_at(middle, Vector3.UP if absf(out.y) < 0.9 else side)
				sun.look_at_from_position(Vector3.ZERO, -(out + side * -0.7 + Vector3.UP * 0.5), Vector3.RIGHT)
			else: # all of it
				var box := mesh.get_aabb()
				eye.position = box.get_center() + Vector3(0.8, 0.7, 1).normalized() * box.size.length() * 1.25
				eye.look_at(box.get_center())
				sun.look_at_from_position(Vector3.ZERO, Vector3(-0.5, -1, -0.4), Vector3.RIGHT)
			for turn in 2:
				paint.set_shader_parameter("colour_map", [before, now][turn][0])
				paint.set_shader_parameter("detail_map", [before, now][turn][1])
				for frame in 2: await RenderingServer.frame_post_draw
				root.get_texture().get_image().save_png("%s/%s.%d.%s.png" % [words[0], name.get_slice("/", 1) + "-" + name.get_slice("/", 2), view, ["before", "now"][turn]])
	quit()
