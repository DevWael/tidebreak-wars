# Makes the flags of the countries in game/assets/flags. The drawings are in the public domain.
#
#     for c in us fr de pk ua ru cn eg kp ir; do curl -fo SVG/$c.svg https://raw.githubusercontent.com/hampusborgos/country-flags/main/svg/$c.svg; done
#     godot --headless --script tools/flags.gd -- SVG game/assets/flags
#
# Source: https://github.com/hampusborgos/country-flags, which takes them from Wikimedia Commons and checks them against
# the laws of each country. Every flag keeps its own proportions, colours and script. Do not turn, mirror or crop them.
extends SceneTree

const FLAGS := {"usa": "us", "france": "fr", "germany": "de", "pakistan": "pk", "ukraine": "ua", "russia": "ru", "china": "cn", "egypt": "eg", "north-korea": "kp", "iran": "ir"}
const WIDTH := 512
const FINER := 4 # drawn larger and then made smaller, for clean edges

func _init() -> void:
	var paths := OS.get_cmdline_user_args()
	for country in FLAGS:
		var svg := FileAccess.get_file_as_string("%s/%s.svg" % [paths[0], FLAGS[country]])
		var flag := Image.new()
		flag.load_svg_from_string(svg)
		var shape := flag.get_size()
		flag.load_svg_from_string(svg, float(WIDTH * FINER) / shape.x)
		var high := roundi(WIDTH * float(flag.get_height()) / flag.get_width())
		flag.convert(Image.FORMAT_RGB8)
		flag.resize(WIDTH, high, Image.INTERPOLATE_LANCZOS)
		flag.save_webp("%s/%s.webp" % [paths[1], country])
		print(country, " ", shape, " -> ", flag.get_size())
	quit()
