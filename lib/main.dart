import 'dart:async';
import 'dart:typed_data';
import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:audio_streamer/audio_streamer.dart';
import 'package:flutter/services.dart';
import 'package:vosk_flutter/vosk_flutter.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:path_provider/path_provider.dart';
import 'dart:io';

void main() {
  runApp(const MyApp());
}

class MyApp extends StatelessWidget {
  const MyApp({super.key});

  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Flutter Demo',
      theme: ThemeData(
        // This is the theme of your application.
        //
        // TRY THIS: Try running your application with "flutter run". You'll see
        // the application has a purple toolbar. Then, without quitting the app,
        // try changing the seedColor in the colorScheme below to Colors.green
        // and then invoke "hot reload" (save your changes or press the "hot
        // reload" button in a Flutter-supported IDE, or press "r" if you used
        // the command line to start the app).
        //
        // Notice that the counter didn't reset back to zero; the application
        // state is not lost during the reload. To reset the state, use hot
        // restart instead.
        //
        // This works for code too, not just values: Most code changes can be
        // tested with just a hot reload.
        colorScheme: ColorScheme.fromSeed(seedColor: Colors.deepPurple),
        useMaterial3: true,
      ),
      home: const MyHomePage(title: 'Flutter Demo Home Page'),
    );
  }
}

class MyHomePage extends StatefulWidget {
  const MyHomePage({super.key, required this.title});

  // This widget is the home page of your application. It is stateful, meaning
  // that it has a State object (defined below) that contains fields that affect
  // how it looks.

  // This class is the configuration for the state. It holds the values (in this
  // case the title) provided by the parent (in this case the App widget) and
  // used by the build method of the State. Fields in a Widget subclass are
  // always marked "final".

  final String title;

  @override
  State<MyHomePage> createState() => _MyHomePageState();
}

class _MyHomePageState extends State<MyHomePage> {
  final AudioStreamer _audioStreamer = AudioStreamer();
  Model? _model;
  Recognizer? _recognizer;
  String _recognizedText = '';
  bool _isListening = false;
  StreamSubscription? _audioSubscription;

  @override
  void initState() {
    super.initState();
    _initVosk();
  }

  Future<void> _initVosk() async {
    // マイク権限の要求
    await Permission.microphone.request();

    final vosk = VoskFlutterPlugin.instance();
    final jaSmallModelPath = await ModelLoader()
        .loadFromAssets('assets/models/vosk-model-small-ja-0.22.zip');

    print('jaSmallModelPath: $jaSmallModelPath');

    final model = await vosk.createModel(jaSmallModelPath);

    _recognizer = await vosk.createRecognizer(
      model: model,
      sampleRate: 44100,
      grammar: [
        'な',
        'む',
        'あ',
        'み',
        'だ',
        'ぶつ',
      ],
    );
  }

  void _startListening() async {
    if (_recognizer == null) return;

    setState(() {
      _isListening = true;
      _recognizedText = '聞いています...';
    });

    _audioSubscription =
        _audioStreamer.audioStream.listen((List<double> buffer) async {
      if (_recognizer != null) {
        // Float64からInt16に変換
        final int16Buffer = buffer.map((double value) {
          // [-1.0, 1.0]の範囲から[-32768, 32767]の範囲に変換
          return (value * 32767).round().clamp(-32768, 32767);
        }).toList();

        // Int16ListからUint8Listに変換
        final bytes = Int16List.fromList(int16Buffer).buffer.asUint8List();

        final result = await _recognizer!.acceptWaveformBytes(bytes);
        print('Accepted waveform result: $result'); // デバッグ用

        // 部分的な結果を取得してログ出力
        final partial = await _recognizer!.getPartialResult();
        print('Partial result: $partial');

        if (result) {
          final jsonText = await _recognizer!.getFinalResult();
          print('Raw JSON response: $jsonText');

          try {
            final Map<String, dynamic> jsonResult = json.decode(jsonText);
            final text = jsonResult['text'] as String;
            print('Parsed text: $text');
            if (text.isNotEmpty) {
              setState(() {
                _recognizedText = text;
              });
            }
          } catch (e) {
            print('JSON parse error: $e');
          }
        }
      }
    });
  }

  void _stopListening() async {
    _audioSubscription?.cancel();
    setState(() {
      _isListening = false;
    });
  }

  @override
  void dispose() {
    _audioSubscription?.cancel();
    _recognizer?.dispose();
    _model?.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: Theme.of(context).colorScheme.inversePrimary,
        title: Text(widget.title),
      ),
      body: Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: <Widget>[
            Padding(
              padding: const EdgeInsets.all(16.0),
              child: Text(
                _recognizedText,
                style: const TextStyle(fontSize: 18),
                textAlign: TextAlign.center,
              ),
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: _isListening ? _stopListening : _startListening,
        tooltip: _isListening ? '停止' : '開始',
        child: Icon(_isListening ? Icons.stop : Icons.mic),
      ),
    );
  }
}
