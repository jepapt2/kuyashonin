import 'package:freezed_annotation/freezed_annotation.dart';

part 'audio_state_model.freezed.dart';

@freezed
class AudioStateModel with _$AudioStateModel {
  const factory AudioStateModel({
    required bool isListening,
    required String recognizedText,
  }) = _AudioStateModel;
}
