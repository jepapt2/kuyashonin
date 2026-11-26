#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Networking;
using Stopwatch = System.Diagnostics.Stopwatch;

public sealed class AndroidVoskInput : MonoBehaviour
{
    private const string ModelName = "vosk-model-small-ja-0.22";
    private const int ChunkFrames = 320;
    private const float SpeechRms = 0.015f;
    private const float SpeechOnsetSeconds = 0.06f;
    private const int PreRollChunks = 8;
    private const int BeforeOnsetChunks = 2;
    private IntPtr model;
    private IntPtr recognizer;
    private AudioClip clip;
    private int cursor;
    private long recognitionTicks;
    private long recordingStarted;
    public double ProcessingSeconds => (double)recognitionTicks / Stopwatch.Frequency;
    public double ElapsedSeconds => (double)(Stopwatch.GetTimestamp() - recordingStarted) / Stopwatch.Frequency;
    private float[] samples;
    private readonly short[] pcm = new short[ChunkFrames];
    private readonly short[][] preRoll = new short[PreRollChunks][];
    private readonly int[] preRollLengths = new int[PreRollChunks];
    private int preRollPosition;
    private int preRollCount;
    private int loudFrames;
    private bool speechStarted;

    public IEnumerator StartRecording(string grammar, Action ready, Action failed)
    {
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            bool answered = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => answered = true;
            callbacks.PermissionDenied += _ => answered = true;
            callbacks.PermissionDeniedAndDontAskAgain += _ => answered = true;
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
            yield return new WaitUntil(() => answered);
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                failed();
                yield break;
            }
        }

        if (model == IntPtr.Zero)
        {
            string root = Application.persistentDataPath;
            string path = Path.Combine(root, ModelName);
            if (!Directory.Exists(path))
            {
                string archive = Path.Combine(root, ModelName + ".zip");
                using var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/" + ModelName + ".zip");
                request.downloadHandler = new DownloadHandlerFile(archive) { removeFileOnAbort = true };
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError(request.error);
                    failed();
                    yield break;
                }

                Task extraction = Task.Run(() => ExtractModel(archive, root, path));
                yield return new WaitUntil(() => extraction.IsCompleted);
                if (extraction.IsFaulted)
                {
                    Debug.LogException(extraction.Exception);
                    failed();
                    yield break;
                }
            }

            try { model = vosk_model_new(path); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        if (model != IntPtr.Zero && OpenMicrophone(grammar))
        {
            ready();
            yield break;
        }

        failed();
    }

    private static void ExtractModel(string archive, string root, string path)
    {
        string staging = Path.Combine(root, ModelName + "-extracting");
        if (Directory.Exists(staging))
            Directory.Delete(staging, true);
        try
        {
            ZipFile.ExtractToDirectory(archive, staging);
            Directory.Move(Path.Combine(staging, ModelName), path);
        }
        finally
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, true);
            File.Delete(archive);
        }
    }

    private bool OpenMicrophone(string grammar)
    {
        try
        {
            recognitionTicks = 0;
            recordingStarted = Stopwatch.GetTimestamp();
            clip = Microphone.Start(null, true, 4, 16000);
            if (clip == null)
                return false;

            cursor = 0;
            ResetSpeechGate();
            for (int i = 0; i < preRoll.Length; i++)
                preRoll[i] ??= new short[ChunkFrames];
            samples = new float[ChunkFrames * clip.channels];
            recognizer = vosk_recognizer_new_grm(model, clip.frequency, grammar);
            if (recognizer != IntPtr.Zero)
                return true;
        }
        catch (Exception exception) { Debug.LogException(exception); }

        StopRecording();
        return false;
    }

    public string Poll(bool finish = false)
    {
        if (recognizer == IntPtr.Zero)
            return null;

        int position = Microphone.GetPosition(null);
        if (position >= 0)
        {
            int available = (position - cursor + clip.samples) % clip.samples;
            while (available >= ChunkFrames || (finish && available > 0))
            {
                int frames = Math.Min(available, ChunkFrames);
                if (!clip.GetData(samples, cursor))
                    break;

                float squareSum = 0;
                for (int i = 0; i < frames; i++)
                {
                    float sum = 0;
                    for (int channel = 0; channel < clip.channels; channel++)
                        sum += samples[i * clip.channels + channel];
                    float sample = Mathf.Clamp(sum / clip.channels, -1f, 1f);
                    squareSum += sample * sample;
                    pcm[i] = (short)Mathf.RoundToInt(sample * short.MaxValue);
                }

                cursor = (cursor + frames) % clip.samples;
                available -= frames;
                string transcript = ProcessChunk(frames, squareSum / frames);
                if (transcript != null)
                    return transcript;
            }
        }

        if (!finish || !speechStarted)
            return null;

        string finalTranscript = ReadResult(true);
        ResetSpeechGate();
        return IsRecognized(finalTranscript) ? finalTranscript : null;
    }

    private string ProcessChunk(int frames, float meanSquare)
    {
        if (speechStarted)
            return Feed(pcm, frames);

        Array.Copy(pcm, preRoll[preRollPosition], frames);
        preRollLengths[preRollPosition] = frames;
        preRollPosition = (preRollPosition + 1) % PreRollChunks;
        preRollCount = Math.Min(preRollCount + 1, PreRollChunks);
        loudFrames = meanSquare >= SpeechRms * SpeechRms ? loudFrames + frames : 0;
        if (loudFrames < clip.frequency * SpeechOnsetSeconds)
            return null;

        speechStarted = true;
        int onsetChunks = (loudFrames + ChunkFrames - 1) / ChunkFrames;
        int count = Math.Min(preRollCount, onsetChunks + BeforeOnsetChunks);
        int first = (preRollPosition - count + PreRollChunks) % PreRollChunks;
        for (int i = 0; i < count && speechStarted; i++)
        {
            int slot = (first + i) % PreRollChunks;
            string transcript = Feed(preRoll[slot], preRollLengths[slot]);
            if (transcript != null)
                return transcript;
        }
        return null;
    }

    private string Feed(short[] buffer, int frames)
    {
        long started = Stopwatch.GetTimestamp();
        int accepted = vosk_recognizer_accept_waveform_s(recognizer, buffer, frames);
        recognitionTicks += Stopwatch.GetTimestamp() - started;
        if (accepted < 0)
            throw new InvalidOperationException("Vosk failed to process microphone audio.");
        if (accepted == 0)
            return null;

        string transcript = ReadResult(false);
        if (IsRecognized(transcript))
            return transcript;

        ResetSpeechGate();
        return null;
    }

    private static bool IsRecognized(string transcript) =>
        !string.IsNullOrWhiteSpace(transcript) && transcript.Trim() != "[unk]";

    private void ResetSpeechGate()
    {
        preRollPosition = 0;
        preRollCount = 0;
        loudFrames = 0;
        speechStarted = false;
    }

    private string ReadResult(bool finalize)
    {
        long started = Stopwatch.GetTimestamp();
        IntPtr result = finalize ? vosk_recognizer_final_result(recognizer) : vosk_recognizer_result(recognizer);
        recognitionTicks += Stopwatch.GetTimestamp() - started;
        return ReadText(result);
    }

    public void StopRecording()
    {
        if (clip != null)
        {
            Microphone.End(null);
            Destroy(clip);
            clip = null;
        }
        if (recognizer != IntPtr.Zero)
        {
            vosk_recognizer_free(recognizer);
            recognizer = IntPtr.Zero;
        }
    }

    private void OnDestroy()
    {
        StopRecording();
        if (model != IntPtr.Zero)
            vosk_model_free(model);
    }

    public string PartialTranscript()
    {
        if (recognizer == IntPtr.Zero || !speechStarted)
            return null;
        IntPtr result = vosk_recognizer_partial_result(recognizer);
        string partial = result == IntPtr.Zero
            ? null
            : JsonUtility.FromJson<Result>(Marshal.PtrToStringUTF8(result))?.partial;
        return IsRecognized(partial) ? partial : null;
    }

    private static string ReadText(IntPtr result) => result == IntPtr.Zero
        ? null
        : JsonUtility.FromJson<Result>(Marshal.PtrToStringUTF8(result))?.text;

    [Serializable]
    private sealed class Result
    {
        public string text = null;
        public string partial = null;
    }

    [DllImport("vosk")] private static extern IntPtr vosk_model_new([MarshalAs(UnmanagedType.LPUTF8Str)] string path);
    [DllImport("vosk")] private static extern void vosk_model_free(IntPtr model);
    [DllImport("vosk")] private static extern IntPtr vosk_recognizer_new_grm(IntPtr model, float rate, [MarshalAs(UnmanagedType.LPUTF8Str)] string grammar);
    [DllImport("vosk")] private static extern int vosk_recognizer_accept_waveform_s(IntPtr recognizer, [In] short[] samples, int length);
    [DllImport("vosk")] private static extern IntPtr vosk_recognizer_result(IntPtr recognizer);
    [DllImport("vosk")] private static extern IntPtr vosk_recognizer_partial_result(IntPtr recognizer);
    [DllImport("vosk")] private static extern IntPtr vosk_recognizer_final_result(IntPtr recognizer);
    [DllImport("vosk")] private static extern void vosk_recognizer_free(IntPtr recognizer);
}
#endif
