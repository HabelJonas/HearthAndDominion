using UnityEditor;
using UnityEngine;

namespace HearthAndDominion.Editor
{
    /// <summary>Music stays packed and is read bit by bit while it plays.</summary>
    public sealed class MusicImporter : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Music/")) return; var importer = (AudioImporter)assetImporter; importer.loadInBackground = true; importer.ambisonic = false;
            importer.defaultSampleSettings = new AudioImporterSampleSettings { loadType = AudioClipLoadType.Streaming, compressionFormat = AudioCompressionFormat.Vorbis, quality = .8f, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate };
        }
    }
}
