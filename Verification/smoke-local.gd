extends SceneTree

func _initialize() -> void:
	call_deferred("run")

func require(condition: bool, message: String) -> bool:
	if not condition:
		push_error(message)
		quit(1)
	return condition

func mouse_button(point: Vector2, pressed: bool) -> void:
	var event := InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_LEFT
	event.pressed = pressed
	event.position = point
	event.global_position = point
	root.push_input(event)

func click(point: Vector2) -> void:
	mouse_button(point, true)
	mouse_button(point, false)

func tap(point: Vector2) -> void:
	for pressed in [true, false]:
		var event := InputEventScreenTouch.new()
		event.index = 0
		event.pressed = pressed
		event.position = point
		root.push_input(event)

func drag(origin: Vector2, destination: Vector2) -> void:
	mouse_button(origin, true)
	var event := InputEventMouseMotion.new()
	event.button_mask = MOUSE_BUTTON_MASK_LEFT
	event.position = destination
	event.global_position = destination
	event.relative = destination - origin
	root.push_input(event)
	mouse_button(destination, false)

func square(board: Control, row: int, column: int) -> Vector2:
	var rect := board.get_global_rect()
	var width := minf(rect.size.x, (root.size.y - 290) * 0.85) if root.size.x >= 1025 else rect.size.x
	var scale := minf((width - 20.0) / 540, (rect.size.y - 48.0) / 600)
	var offset := (rect.size - Vector2(540, 600) * scale) / 2
	return rect.position + offset + Vector2(30 + column * 60, 30 + row * 60) * scale

func button(scene: Node, title: String) -> Button:
	for child in scene.find_children("*", "Button", true, false):
		if child.text == title:
			return child
	return null

func run() -> void:
	root.size = Vector2i(1280, 720)
	var game := (load("res://Scenes/Main.tscn") as PackedScene).instantiate()
	root.add_child(game)
	await process_frame
	await process_frame
	var board := game.find_child("ClassicBoard", true, false) as Control
	var moves := game.find_child("MoveList", true, false) as ItemList
	if not require(board != null and moves != null, "Main scene did not initialize"):
		return

	click(square(board, 6, 4))
	click(square(board, 5, 4))
	if not require(moves.item_count == 1 and "P5+1" in moves.get_item_text(0), "Click did not commit the red pawn move"):
		return

	drag(square(board, 3, 4), square(board, 4, 5))
	if not require(moves.item_count == 1, "Illegal drop committed a move"):
		return
	drag(square(board, 3, 4), square(board, 4, 4))
	if not require(moves.item_count == 2, "Legal drop did not commit exactly one move"):
		return

	button(game, "⏮").pressed.emit()
	click(square(board, 6, 0))
	click(square(board, 5, 0))
	if not require(moves.item_count == 2, "Replay allowed a live move"):
		return

	button(game, "⏭").pressed.emit()
	button(game, "Đầu hàng").pressed.emit()
	if not require(game.find_children("*", "Label", true, false).any(func(label):
		return label.text == "Đen thắng!" and label.is_visible_in_tree()), "Resignation overlay did not appear"):
		return

	button(game, "Ván mới").pressed.emit()
	if not require(moves.item_count == 0, "New game retained history"):
		return
	root.size = Vector2i(390, 844)
	await process_frame
	await process_frame
	tap(square(board, 6, 0))
	tap(square(board, 5, 0))
	if not require(moves.item_count == 1 and "P9+1" in moves.get_item_text(0), "Touch did not commit exactly one move after resize"):
		return

	print("Local smoke: click, invalid drag, legal drag, replay lock, resignation, reset, resize and touch passed")
	quit()
