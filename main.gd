extends Control
## Desktop preview. Native microphone/Vosk integration is a separate migration step.

const INK = Color("302b25")
const VERMILION = Color("a43b2c")
var stages: Array = []
var stage_index := 0
var round_index := 0
var score := 0
var combo := 0
var max_combo := 0
var correct_count := 0
var failures := 0
var listening := false
var deadline_ms := 0
var content: VBoxContainer
var clock_label: Label
var status_label: Label
var answer_input: LineEdit
var start_button: Button
var submit_button: Button
var next_button: Button


func _ready() -> void:
	var ui_theme := Theme.new()
	ui_theme.default_font = load("res://assets/Fonts/KaiseiTokumin-Bold.ttf")
	ui_theme.default_font_size = 24
	ui_theme.set_color("font_color", "Label", INK)
	theme = ui_theme
	var background := TextureRect.new()
	background.texture = load("res://assets/UI/aged-paper.png")
	background.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	background.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	background.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(background)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side in ["left", "right", "top", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 32)
	add_child(margin)
	content = VBoxContainer.new()
	content.add_theme_constant_override("separation", 14)
	margin.add_child(content)
	for number in range(1, 4):
		var path := "res://assets/Stages/Stage%02d.json" % number
		stages.append(JSON.parse_string(FileAccess.get_file_as_string(path)))
	show_selection()


func clear_content() -> void:
	listening = false
	clock_label = null
	for child in content.get_children():
		content.remove_child(child)
		child.queue_free()


func label(text: String, font_size: int = 28) -> Label:
	var item := Label.new()
	item.text = text
	item.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	item.add_theme_font_size_override("font_size", font_size)
	content.add_child(item)
	return item


func button(text: String, action: Callable, primary: bool = false) -> Button:
	var item := Button.new()
	item.text = text
	item.custom_minimum_size.y = 58
	var style := StyleBoxTexture.new()
	style.texture = load("res://assets/UI/brush-primary.png" if primary else "res://assets/UI/brush-secondary.png")
	for side in [SIDE_LEFT, SIDE_RIGHT, SIDE_TOP, SIDE_BOTTOM]:
		style.set_texture_margin(side, 24)
	for state in ["normal", "hover", "pressed", "focus", "disabled"]:
		item.add_theme_stylebox_override(state, style)
	item.add_theme_color_override("font_color", Color.WHITE if primary else INK)
	item.add_theme_color_override("font_hover_color", Color.WHITE if primary else INK)
	item.add_theme_color_override("font_pressed_color", Color.WHITE if primary else INK)
	item.pressed.connect(action)
	content.add_child(item)
	return item


func show_selection() -> void:
	clear_content()
	label("空也上人", 60)
	label("ステージを選ぶ", 30)
	for index in range(stages.size()):
		var stage: Dictionary = stages[index]
		button("%d  %s　・　%s" % [index + 1, stage.title, stage.difficulty], begin_stage.bind(index), true)
	label("仮入力で遊べる試作版 · 音声認識は未接続", 20)


func begin_stage(index: int) -> void:
	stage_index = index
	round_index = 0
	score = 0
	combo = 0
	max_combo = 0
	correct_count = 0
	failures = 0
	show_round()


func current_round() -> Dictionary:
	return stages[stage_index].rounds[round_index]


func expected_answer() -> String:
	var readings: Array = []
	for cue in current_round().cues:
		readings.append(cue.reading)
	if stages[stage_index].get("rightToLeft", false):
		readings.reverse()
	return "".join(readings)


func show_round() -> void:
	clear_content()
	label("%s　%d / %d　　%d点　%dコンボ" % [stages[stage_index].title, round_index + 1, stages[stage_index].rounds.size(), score, combo], 26)
	label(current_round().get("introduction", "表示の順に唱える"), 30)
	label("← 右から左へ" if stages[stage_index].get("rightToLeft", false) else "左から右へ →", 22)
	var cards := HBoxContainer.new()
	cards.alignment = BoxContainer.ALIGNMENT_CENTER
	cards.size_flags_vertical = Control.SIZE_EXPAND_FILL
	content.add_child(cards)
	for cue in current_round().cues:
		var card := PanelContainer.new()
		card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		var paper := StyleBoxTexture.new()
		paper.texture = load("res://assets/UI/aged-card.png")
		for side in [SIDE_LEFT, SIDE_RIGHT, SIDE_TOP, SIDE_BOTTOM]:
			paper.set_texture_margin(side, 24)
			paper.set_content_margin(side, 12)
		card.add_theme_stylebox_override("panel", paper)
		cards.add_child(card)
		var stack := VBoxContainer.new()
		stack.alignment = BoxContainer.ALIGNMENT_CENTER
		card.add_child(stack)
		if cue.has("image"):
			var photo := TextureRect.new()
			photo.texture = load("res://assets/%s.jpg" % cue.image)
			photo.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
			photo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
			photo.custom_minimum_size.y = 90
			stack.add_child(photo)
		if not cue.has("image") or cue.get("showReading", false):
			var reading := Label.new()
			reading.text = cue.reading
			reading.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
			reading.add_theme_font_size_override("font_size", 44)
			stack.add_child(reading)
	clock_label = label("残り %.1f 秒" % current_round().timeLimitSeconds, 24)
	status_label = label("開始してから、読みを入力してください", 22)
	answer_input = LineEdit.new()
	answer_input.placeholder_text = "ひらがなで回答（仮入力）"
	answer_input.editable = false
	answer_input.text_submitted.connect(submit_transcript)
	content.add_child(answer_input)
	var actions := HBoxContainer.new()
	content.add_child(actions)
	start_button = button("回答を始める", start_listening, true)
	submit_button = button("回答する", func(): submit_transcript(answer_input.text))
	submit_button.disabled = true
	next_button = button("結果へ" if round_index + 1 == stages[stage_index].rounds.size() else "次へ", advance)
	next_button.visible = false
	var back_button := button("ステージ選択へ", show_selection)
	for action in [start_button, submit_button, next_button, back_button]:
		action.reparent(actions)
		action.size_flags_horizontal = Control.SIZE_EXPAND_FILL


func start_listening() -> void:
	deadline_ms = Time.get_ticks_msec() + int(float(current_round().timeLimitSeconds) * 1000.0)
	listening = true
	start_button.disabled = true
	submit_button.disabled = false
	answer_input.editable = true
	answer_input.grab_focus()
	status_label.text = "表示の読みをつなげて入力"


func _process(_delta: float) -> void:
	if not listening:
		return
	var remaining := maxi(0, deadline_ms - Time.get_ticks_msec())
	clock_label.text = "残り %.1f 秒" % (remaining / 1000.0)
	if remaining == 0:
		finish_answer(false, "時間切れ")


func normalize(text: String) -> String:
	return text.replace(" ", "").replace("　", "").replace("\t", "").replace("\n", "").replace("\r", "")


## Future speech adapter should pass its final transcript here.
func submit_transcript(transcript: String) -> void:
	if not listening:
		return
	if Time.get_ticks_msec() >= deadline_ms:
		finish_answer(false, "時間切れ")
		return
	var answer := normalize(transcript)
	if answer.is_empty():
		return
	finish_answer(answer == expected_answer(), "読み間違い")


func finish_answer(correct: bool, reason: String) -> void:
	listening = false
	answer_input.editable = false
	submit_button.disabled = true
	if correct:
		combo += 1
		max_combo = maxi(max_combo, combo)
		correct_count += 1
		score += 1000 + 100 * mini(combo - 1, 4)
	else:
		combo = 0
		failures += 1
	status_label.text = "見事" if correct else "無念（%s）" % reason
	status_label.add_theme_color_override("font_color", VERMILION if correct else INK)
	next_button.visible = true
	next_button.grab_focus()


func advance() -> void:
	round_index += 1
	if round_index == stages[stage_index].rounds.size():
		show_results()
	else:
		show_round()


func show_results() -> void:
	clear_content()
	var accuracy := float(correct_count) / float(stages[stage_index].rounds.size())
	var rank := "S" if accuracy == 1.0 else "A" if accuracy >= 0.75 else "B" if accuracy >= 0.5 else "C"
	label("結果", 48)
	label("評価 %s　　%d点" % [rank, score], 48)
	label("正解率 %d%%　最大コンボ %d　失敗 %d" % [roundi(accuracy * 100), max_combo, failures], 28)
	button("もう一度遊ぶ", begin_stage.bind(stage_index), true)
	if stage_index + 1 < stages.size():
		button("次のステージへ", begin_stage.bind(stage_index + 1))
	button("ステージ選択へ", show_selection)
