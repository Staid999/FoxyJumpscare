using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace FoxyJumpscare
{
    [BepInPlugin("com.local.foxyjumpscare", "Foxy Jumpscare", "1.0.0")]
    public class Plugin : BasePlugin
    {
        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> Enabled, Test;
        internal static ConfigEntry<int> Odds, Volume;
        internal static string Folder;

        public override void Load()
        {
            Logger = Log;
            Folder = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            Enabled = Config.Bind("General", "Enabled", true, "Turn random jumpscares on or off");
            Odds = Config.Bind("General", "Chance (1 in X each second)", 5000,
                new ConfigDescription("Lower number = more scares",
                    new AcceptableValueRange<int>(10, 10000)));
            Volume = Config.Bind("General", "Volume", 100,
                new ConfigDescription("Jumpscare volume (percent)",
                    new AcceptableValueRange<int>(0, 100)));
            Test = Config.Bind("Testing", "Test jumpscare", false, "Tick to trigger one after 3 seconds");
            AddComponent<Scare>();
            Log.LogInfo("Foxy Jumpscare loaded");
        }
    }

    public class Scare : MonoBehaviour
    {
        private const float Fps = 30000f / 1001f;

        [DllImport("winmm.dll")]
        private static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);
        private const uint Async = 0x0001, NoDefault = 0x0002, Memory = 0x0004;

        private readonly List<Texture2D> frames = new List<Texture2D>();
        private readonly System.Random random = new System.Random();
        private byte[] wav;
        private IntPtr playing = IntPtr.Zero;
        private float second, start = -1f, testAt = -1f;
        private bool loaded;

        public Scare(IntPtr ptr) : base(ptr) { }

        private void LoadAssets()
        {
            loaded = true;
            try
            {
                string[] files = Directory.GetFiles(Path.Combine(Plugin.Folder, "frames"), "*.png");
                Array.Sort(files, StringComparer.Ordinal);
                foreach (string file in files)
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    ImageConversion.LoadImage(tex, new Il2CppStructArray<byte>(File.ReadAllBytes(file)));
                    tex.hideFlags = HideFlags.HideAndDontSave; // survive map loads
                    frames.Add(tex);
                }
                wav = File.ReadAllBytes(Path.Combine(Plugin.Folder, "scare.wav"));
                Plugin.Logger.LogInfo($"Loaded {frames.Count} frames");
            }
            catch (Exception e) { Plugin.Logger.LogError(e); }
        }

        private void Update()
        {
            if (!loaded) LoadAssets();
            float now = Time.unscaledTime;

            if (Plugin.Test.Value)
            {
                Plugin.Test.Value = false;
                testAt = now + 3f;
            }
            if (testAt >= 0f && now >= testAt)
            {
                testAt = -1f;
                Trigger();
            }

            second += Time.unscaledDeltaTime;
            if (second < 1f) return;
            second = 0f; // no catch-up rolls after a long loading freeze
            if (Plugin.Enabled.Value && start < 0f && random.Next(Plugin.Odds.Value) == 0)
                Trigger();
        }

        private void Trigger()
        {
            if (frames.Count == 0) return;
            start = Time.unscaledTime;
            PlayScream();
        }

        // Played through Windows, with the volume applied to a copy of the samples
        private void PlayScream()
        {
            if (wav == null || Plugin.Volume.Value == 0) return;
            PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
            if (playing != IntPtr.Zero) Marshal.FreeHGlobal(playing);

            byte[] copy = (byte[])wav.Clone();
            float gain = Plugin.Volume.Value / 100f;
            int pos = 12; // skip RIFF header, find the data chunk
            while (pos + 8 <= copy.Length)
            {
                int size = BitConverter.ToInt32(copy, pos + 4);
                if (copy[pos] == 'd' && copy[pos + 1] == 'a' && copy[pos + 2] == 't' && copy[pos + 3] == 'a')
                {
                    int end = Math.Min(copy.Length, pos + 8 + size);
                    for (int i = pos + 8; i + 1 < end; i += 2)
                    {
                        short s = (short)(BitConverter.ToInt16(copy, i) * gain);
                        copy[i] = (byte)s;
                        copy[i + 1] = (byte)(s >> 8);
                    }
                    break;
                }
                pos += 8 + size + (size & 1);
            }

            playing = Marshal.AllocHGlobal(copy.Length);
            Marshal.Copy(copy, 0, playing, copy.Length);
            PlaySound(playing, IntPtr.Zero, Async | NoDefault | Memory);
        }

        private void OnGUI()
        {
            if (start < 0f) return;
            int frame = (int)((Time.unscaledTime - start) * Fps);
            if (frame >= frames.Count) { start = -1f; return; }
            GUI.depth = -10000; // draw above other UI
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), frames[frame]);
        }
    }
}
