@tool
extends EditorPlugin
## Switches on export.gd. Only the editor and an export run this.

var _export := preload("export.gd").new()


func _enter_tree() -> void:
	add_export_plugin(_export)


func _exit_tree() -> void:
	remove_export_plugin(_export)
