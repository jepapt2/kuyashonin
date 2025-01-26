// coverage:ignore-file
// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'audio_state_model.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

T _$identity<T>(T value) => value;

final _privateConstructorUsedError = UnsupportedError(
    'It seems like you constructed your class using `MyClass._()`. This constructor is only meant to be used by freezed and you are not supposed to need it nor use it.\nPlease check the documentation here for more information: https://github.com/rrousselGit/freezed#adding-getters-and-methods-to-our-models');

/// @nodoc
mixin _$AudioStateModel {
  bool get isListening => throw _privateConstructorUsedError;
  String get recognizedText => throw _privateConstructorUsedError;

  /// Create a copy of AudioStateModel
  /// with the given fields replaced by the non-null parameter values.
  @JsonKey(includeFromJson: false, includeToJson: false)
  $AudioStateModelCopyWith<AudioStateModel> get copyWith =>
      throw _privateConstructorUsedError;
}

/// @nodoc
abstract class $AudioStateModelCopyWith<$Res> {
  factory $AudioStateModelCopyWith(
          AudioStateModel value, $Res Function(AudioStateModel) then) =
      _$AudioStateModelCopyWithImpl<$Res, AudioStateModel>;
  @useResult
  $Res call({bool isListening, String recognizedText});
}

/// @nodoc
class _$AudioStateModelCopyWithImpl<$Res, $Val extends AudioStateModel>
    implements $AudioStateModelCopyWith<$Res> {
  _$AudioStateModelCopyWithImpl(this._value, this._then);

  // ignore: unused_field
  final $Val _value;
  // ignore: unused_field
  final $Res Function($Val) _then;

  /// Create a copy of AudioStateModel
  /// with the given fields replaced by the non-null parameter values.
  @pragma('vm:prefer-inline')
  @override
  $Res call({
    Object? isListening = null,
    Object? recognizedText = null,
  }) {
    return _then(_value.copyWith(
      isListening: null == isListening
          ? _value.isListening
          : isListening // ignore: cast_nullable_to_non_nullable
              as bool,
      recognizedText: null == recognizedText
          ? _value.recognizedText
          : recognizedText // ignore: cast_nullable_to_non_nullable
              as String,
    ) as $Val);
  }
}

/// @nodoc
abstract class _$$AudioStateModelImplCopyWith<$Res>
    implements $AudioStateModelCopyWith<$Res> {
  factory _$$AudioStateModelImplCopyWith(_$AudioStateModelImpl value,
          $Res Function(_$AudioStateModelImpl) then) =
      __$$AudioStateModelImplCopyWithImpl<$Res>;
  @override
  @useResult
  $Res call({bool isListening, String recognizedText});
}

/// @nodoc
class __$$AudioStateModelImplCopyWithImpl<$Res>
    extends _$AudioStateModelCopyWithImpl<$Res, _$AudioStateModelImpl>
    implements _$$AudioStateModelImplCopyWith<$Res> {
  __$$AudioStateModelImplCopyWithImpl(
      _$AudioStateModelImpl _value, $Res Function(_$AudioStateModelImpl) _then)
      : super(_value, _then);

  /// Create a copy of AudioStateModel
  /// with the given fields replaced by the non-null parameter values.
  @pragma('vm:prefer-inline')
  @override
  $Res call({
    Object? isListening = null,
    Object? recognizedText = null,
  }) {
    return _then(_$AudioStateModelImpl(
      isListening: null == isListening
          ? _value.isListening
          : isListening // ignore: cast_nullable_to_non_nullable
              as bool,
      recognizedText: null == recognizedText
          ? _value.recognizedText
          : recognizedText // ignore: cast_nullable_to_non_nullable
              as String,
    ));
  }
}

/// @nodoc

class _$AudioStateModelImpl implements _AudioStateModel {
  const _$AudioStateModelImpl(
      {required this.isListening, required this.recognizedText});

  @override
  final bool isListening;
  @override
  final String recognizedText;

  @override
  String toString() {
    return 'AudioStateModel(isListening: $isListening, recognizedText: $recognizedText)';
  }

  @override
  bool operator ==(Object other) {
    return identical(this, other) ||
        (other.runtimeType == runtimeType &&
            other is _$AudioStateModelImpl &&
            (identical(other.isListening, isListening) ||
                other.isListening == isListening) &&
            (identical(other.recognizedText, recognizedText) ||
                other.recognizedText == recognizedText));
  }

  @override
  int get hashCode => Object.hash(runtimeType, isListening, recognizedText);

  /// Create a copy of AudioStateModel
  /// with the given fields replaced by the non-null parameter values.
  @JsonKey(includeFromJson: false, includeToJson: false)
  @override
  @pragma('vm:prefer-inline')
  _$$AudioStateModelImplCopyWith<_$AudioStateModelImpl> get copyWith =>
      __$$AudioStateModelImplCopyWithImpl<_$AudioStateModelImpl>(
          this, _$identity);
}

abstract class _AudioStateModel implements AudioStateModel {
  const factory _AudioStateModel(
      {required final bool isListening,
      required final String recognizedText}) = _$AudioStateModelImpl;

  @override
  bool get isListening;
  @override
  String get recognizedText;

  /// Create a copy of AudioStateModel
  /// with the given fields replaced by the non-null parameter values.
  @override
  @JsonKey(includeFromJson: false, includeToJson: false)
  _$$AudioStateModelImplCopyWith<_$AudioStateModelImpl> get copyWith =>
      throw _privateConstructorUsedError;
}
