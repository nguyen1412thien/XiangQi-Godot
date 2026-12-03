extends SceneTree

func _initialize() -> void:
	call_deferred("capture")

func capture() -> void:
	var arguments := OS.get_cmdline_user_args()
	if arguments.size() != 3:
		push_error("Expected width, height and PNG output path")
		quit(1)
		return

	root.mode = Window.MODE_WINDOWED
	root.size = Vector2i(int(arguments[0]), int(arguments[1]))
	var scene := (load("res://Scenes/Main.tscn") as PackedScene).instantiate()
	root.add_child(scene)
	for frame in range(4):
		await process_frame
	await RenderingServer.frame_post_draw

	var image := root.get_texture().get_image()
	if image == null or image.save_png(arguments[2]) != OK:
		push_error("Failed to capture native viewport")
		quit(1)
		return

	print("Rendered viewport ", root.size, ", image ", image.get_size(), ", screen scale ",
		DisplayServer.screen_get_scale())
	quit()
