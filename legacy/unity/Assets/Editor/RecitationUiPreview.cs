using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Renders the real runtime UI without microphones or a device. Does not save or replace scenes.
public static class RecitationUiPreview
{
    [MenuItem("Tools/Kuyashonin/Export UI previews")]
    public static void Export()
    {
        string folder = Path.GetFullPath(".utmp/UiPreviews");
        Directory.CreateDirectory(folder);
        var root = new GameObject("Temporary UI preview");
        var cameraObject = new GameObject("Temporary preview camera", typeof(Camera));
        var target = new RenderTexture(1280, 720, 24);
        try
        {
            var component = root.AddComponent<RecitationPrototype>();
            if (root.transform.childCount == 0) Invoke(component, "Awake");
            var canvas = root.GetComponentInChildren<Canvas>(true);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.96f, .94f, .88f);
            camera.orthographic = true;
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Capture(camera, target, folder, "01-selection");
            Invoke(component, "SelectStage", 1);
            var round = (RecitationRound)typeof(RecitationPrototype).GetField("round", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component);
            for (int i = 0; i < 2; i++)
            {
                round.Start(0);
                round.Submit(round.Answer, 1);
                round.Next();
            }
            Invoke(component, "Render");
            Capture(camera, target, folder, "02-right-to-left");
            while (round.State != RecitationRound.Phase.Completed)
            {
                round.Start(0);
                round.Submit(round.Answer, 1);
                round.Next();
            }
            Invoke(component, "Render");
            Capture(camera, target, folder, "03-results");
            Invoke(component, "SelectStage", 2);
            round = (RecitationRound)typeof(RecitationPrototype).GetField("round", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component);
            for (int i = 0; i < 3; i++)
            {
                round.Start(0);
                round.Submit(round.Answer, 1);
                round.Next();
            }
            Invoke(component, "Render");
            Capture(camera, target, folder, "04-six-tiles");
            Invoke(component, "SelectStage", 0);
            round = (RecitationRound)typeof(RecitationPrototype).GetField("round", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component);
            for (int i = 1; i < round.RoundCount; i++)
            {
                round.Start(0);
                round.Submit(round.Answer, 1);
                round.Next();
            }
            Invoke(component, "Render");
            Capture(camera, target, folder, "05-photo");
            round.Start(Time.unscaledTimeAsDouble);
            Invoke(component, "Render");
            root.GetComponentInChildren<RecordingPulse>(true).ShowProgress(.45f);
            Capture(camera, target, folder, "06-listening");
            component.SubmitTranscript("[unk]");
            Capture(camera, target, folder, "07-incorrect");
            Invoke(component, "SelectStage", 0);
            round = (RecitationRound)typeof(RecitationPrototype).GetField("round", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component);
            round.Start(Time.unscaledTimeAsDouble);
            component.SubmitTranscript(round.Answer);
            Capture(camera, target, folder, "08-correct");
            Debug.Log("UI previews exported to " + folder);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(target);
        }
    }

    private static void Invoke(object instance, string name, params object[] args) =>
        instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, args);

    private static void Capture(Camera camera, RenderTexture target, string folder, string name)
    {
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
        }
    }
}
