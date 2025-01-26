import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:audio_streamer/audio_streamer.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:vosk_flutter/vosk_flutter.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:kuyashonin/models/audio_state_model.dart';

part 'audio_state_provider.g.dart';

@riverpod
class AudioState extends _$AudioState {
  final AudioStreamer _audioStreamer = AudioStreamer();
  late Model _model;
  late Recognizer _recognizer;
  late StreamSubscription _audioSubscription;

  @override
  AudioStateModel build() {
    ref.onDispose(() {
      _audioSubscription.cancel();
      _recognizer.dispose();
      _model.dispose();
    });

    _initVosk();

    return const AudioStateModel(
      isListening: false,
      recognizedText: '',
    );
  }

  Future<void> _initVosk() async {
    await Permission.microphone.request();

    final vosk = VoskFlutterPlugin.instance();
    final jaSmallModelPath = await ModelLoader()
        .loadFromAssets('assets/models/vosk-model-small-ja-0.22.zip');

    _model = await vosk.createModel(jaSmallModelPath);
    _recognizer = await vosk.createRecognizer(
      model: _model,
      sampleRate: 16000,
      grammar: ['なむあみだぶつ'],
    );
  }

  Future<void> startListening() async {
    state = state.copyWith(
      isListening: true,
      recognizedText: '聞いています...',
    );

    _audioSubscription = _audioStreamer.audioStream.listen((buffer) async {
      final int16Buffer = buffer.map((value) {
        return (value * 32767).round().clamp(-32768, 32767);
      }).toList();

      final bytes = Int16List.fromList(int16Buffer).buffer.asUint8List();
      final result = await _recognizer!.acceptWaveformBytes(bytes);

      if (result) {
        final jsonText = await _recognizer.getFinalResult();
        try {
          final jsonResult = json.decode(jsonText);
          final text = jsonResult['text'] as String;
          if (text.isNotEmpty) {
            state = state.copyWith(recognizedText: text);
          }
        } catch (e) {
          print('JSON parse error: $e');
        }
      }
    });
  }

  void stopListening() {
    _audioSubscription?.cancel();
    state = state.copyWith(isListening: false);
  }
}
