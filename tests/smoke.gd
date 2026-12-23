extends SceneTree

var checks := 0
var errors := 0


func _initialize() -> void:
	_run.call_deferred()


func check(condition: bool, description: String) -> void:
	checks += 1
	if not condition:
		errors += 1
		push_error(description)


func _run() -> void:
	var game = load("res://main.tscn").instantiate()
	root.add_child(game)
	await process_frame
	check(game.stages.size() == 3, "Three stages load")
	check(game.content.get_child_count() == 6, "Selection screen contains three stages")
	var total_rounds := 0
	for stage in game.stages:
		total_rounds += stage.rounds.size()
		for round_data in stage.rounds:
			check(round_data.timeLimitSeconds > 0, "Round has a positive time limit")
			check(not round_data.cues.is_empty(), "Round contains cues")
			for cue in round_data.cues:
				if cue.has("image"):
					check(ResourceLoader.exists("res://assets/%s.jpg" % cue.image), "Photo exists")
	check(total_rounds == 21, "All 21 rounds load")
	game.begin_stage(1)
	check(game.expected_answer() == "なむあみ", "Right-to-left reverses tokens, not kana")
	check(not game.listening, "Introduction does not start the timer")
	game.submit_transcript("なむあみ")
	check(game.score == 0, "Cannot answer before starting")
	game.start_listening()
	game.submit_transcript("　\t\n ")
	check(game.listening and game.failures == 0, "Empty input is not a failed answer")
	game.submit_transcript("なむ あみ")
	check(game.correct_count == 1 and game.score == 1000, "Whitespace is ignored")
	game.submit_transcript("なむあみ")
	check(game.score == 1000, "Duplicate transcript cannot award points twice")
	game.advance()
	game.start_listening()
	game.submit_transcript("間違い")
	check(game.failures == 1 and game.combo == 0, "Incorrect answer resets combo")
	check(game.next_button.visible, "Incorrect answer can advance")
	game.advance()
	game.start_listening()
	game.deadline_ms = Time.get_ticks_msec()
	game.submit_transcript(game.expected_answer())
	check(game.failures == 2 and game.score == 1000, "Answer at deadline is timed out")
	game.advance()
	game.start_listening()
	game.submit_transcript(game.expected_answer())
	check(game.score == 2000 and game.combo == 1, "Success after failure starts a new combo")
	game.advance()
	game.start_listening()
	game.deadline_ms = Time.get_ticks_msec() - 1
	game._process(0.0)
	check(game.failures == 3 and not game.listening, "Idle timeout is counted once")
	game._process(0.0)
	check(game.failures == 3, "Repeated frames cannot duplicate timeout")
	game.advance()
	check(game.content.get_child(1).text.contains("評価 C"), "Mixed results use correct grade")

	for stage_index in range(3):
		game.begin_stage(stage_index)
		check(game.score == 0 and game.failures == 0 and game.combo == 0, "Stage start resets results")
		var expected_score := 0
		var rounds: int = game.stages[stage_index].rounds.size()
		for index in range(rounds):
			await process_frame
			await process_frame
			check(game.answer_input.get_global_rect().end.y <= root.get_visible_rect().end.y, "Answer field fits viewport")
			check(game.start_button.get_global_rect().end.y <= root.get_visible_rect().end.y, "Buttons fit viewport")
			game.start_listening()
			game.submit_transcript(game.expected_answer())
			expected_score += 1000 + 100 * mini(index, 4)
			check(game.score == expected_score, "Combo scoring, including capped bonus")
			check(game.correct_count == index + 1, "Correct count matches progress")
			game.advance()
		check(game.content.get_child(1).text.contains("評価 S"), "Perfect play receives S")
		check(game.max_combo == rounds and game.failures == 0, "Perfect results retain max combo")
		var expected_children := 6 if stage_index < 2 else 5
		check(game.content.get_child_count() == expected_children, "Last stage omits next-stage button")
	game.begin_stage(0)
	check(game.round_index == 0 and game.score == 0 and game.max_combo == 0, "Replay resets all results")
	game.start_listening()
	game.show_selection()
	check(not game.listening, "Leaving a round stops its timer")
	game.queue_free()
	await process_frame
	print("Godot smoke: %d checks, %d failures" % [checks, errors])
	quit(1 if errors else 0)
