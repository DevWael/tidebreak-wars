@tool
extends EditorExportPlugin
## Models and fonts lie in the package in blocks of 4 KB, each packed alone, because the engine saves them so. Here each of them
## becomes one block, packed as well as zstd can. The engine reads the size of the blocks from the file, so it needs no change, and
## what it reads is the same to the last byte. This saves a third of the models. docs/download-parts.md
##
## How well zstd packs stands in project.godot: compression/formats/zstd/compression_level.editor

const MAGIC := "RSCC"
const ZSTD := FileAccess.COMPRESSION_ZSTD

var _for_apple := false # a package for Apple processors alone
var _files := 0
var _before := 0
var _after := 0


func _get_name() -> String:
	return "Tight"


func _export_begin(features: PackedStringArray, _is_debug: bool, _path: String, _flags: int) -> void:
	_for_apple = features.has("macos") and features.has("arm64") and not features.has("x86_64")
	_files = 0
	_before = 0
	_after = 0


func _export_file(path: String, _type: String, _features: PackedStringArray) -> void:
	if path.begins_with("res://addons/"):
		skip()
		return
	var from := path
	var sign_ := path + ".import"
	if FileAccess.file_exists(sign_):
		var settings := ConfigFile.new()
		if settings.load(sign_) != OK:
			return
		if _for_apple and settings.has_section_key("remap", "path.bptc"):
			_take_bptc(sign_, settings)
			return
		if not settings.has_section_key("remap", "path"):
			return
		from = settings.get_value("remap", "path")
	if not from.get_extension() in ["scn", "res", "fontdata"]:
		return
	var old := FileAccess.get_file_as_bytes(from)
	var new := packed(old)
	if new.is_empty():
		return
	if from != path:
		# The engine looks here for the file that it has made of this one.
		add_file(sign_, (FileAccess.get_file_as_string(sign_).get_slice("\n[deps]", 0) + "\n").to_utf8_buffer(), false)
	add_file(from, new, false)
	skip()
	_files += 1
	_before += old.size()
	_after += new.size()


## For Apple processors alone Godot takes pictures in another form (ASTC). They are 157 MB larger in the .zip, because src/Pictures packs only BPTC, and every
## Mac with macOS 13 reads BPTC as well: until 0.26 all Macs had them. So these go along, as the only form there is.
func _take_bptc(sign_: String, settings: ConfigFile) -> void:
	var from: String = settings.get_value("remap", "path.bptc")
	var lines := PackedStringArray()
	for line in FileAccess.get_file_as_string(sign_).get_slice("\n[deps]", 0).split("\n"):
		if line.begins_with("path.bptc="):
			lines.append(line.replace("path.bptc=", "path="))
		elif not line.begins_with("path."):
			lines.append(line)
	add_file(sign_, ("\n".join(lines) + "\n").to_utf8_buffer(), false)
	add_file(from, FileAccess.get_file_as_bytes(from), false)
	skip()


func _export_end() -> void:
	print("Tight: %d models and fonts, %d -> %d bytes" % [_files, _before, _after])


## The same file in one block, or nothing when that is not possible or not smaller.
static func packed(old: PackedByteArray) -> PackedByteArray:
	if old.size() < 24 or old.slice(0, 4).get_string_from_ascii() != MAGIC or old.decode_u32(4) != ZSTD:
		return PackedByteArray()
	var data := unpacked(old)
	if data.is_empty():
		return PackedByteArray()
	# One block that is larger than all there is: then no empty one comes behind it.
	var block := data.compress(ZSTD)
	var new := PackedByteArray()
	new.resize(20)
	for n in 4:
		new[n] = old[n]
	new.encode_u32(4, ZSTD)
	new.encode_u32(8, data.size() + 1)
	new.encode_u32(12, data.size())
	new.encode_u32(16, block.size())
	new.append_array(block)
	new.append_array(old.slice(0, 4))
	if new.size() >= old.size() or unpacked(new) != data:
		return PackedByteArray()
	return new


static func unpacked(file: PackedByteArray) -> PackedByteArray:
	var size := file.decode_u32(8)
	var left := file.decode_u32(12)
	var count := left / size + 1
	var at := 16 + 4 * count
	var data := PackedByteArray()
	for n in count:
		var length := file.decode_u32(16 + 4 * n)
		if left > 0:
			var part := file.slice(at, at + length).decompress(mini(size, left), ZSTD)
			if part.size() != mini(size, left):
				return PackedByteArray()
			data.append_array(part)
			left -= part.size()
		at += length
	return data
