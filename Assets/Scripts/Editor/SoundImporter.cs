using UnityEditor;
using UnityEngine;

namespace HearthAndDominion.Editor
{
    /// <summary>Short sounds lie unpacked in memory, so that they start at once. Voices and everything long stays packed.</summary>
    public sealed class SoundImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/";
        void OnPreprocessAudio()
        {
            bool voice = assetPath.StartsWith(Folder + "Voices/"); if (!voice && !assetPath.StartsWith(Folder + "Sounds/")) return; var importer = (AudioImporter)assetImporter; importer.loadInBackground = true; importer.ambisonic = false; bool small = new System.IO.FileInfo(assetPath).Length < 40000;
            importer.defaultSampleSettings = new AudioImporterSampleSettings { loadType = voice || !small ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, compressionFormat = AudioCompressionFormat.Vorbis, quality = .85f, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate, preloadAudioData = true };
        }
    }
}
