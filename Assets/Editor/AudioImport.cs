using System.IO;
using UnityEditor;
using UnityEngine;

namespace PingGame.EditorTools
{
    /// <summary>
    /// Assets/Resources の Music・Crowd・Voice の音声を取り込むときの設定。
    /// 曲とざわめきは長いので、圧縮したままメモリに置く（展開して置くと1曲で数十MBになる）。
    /// 歓声・観客の反応・実況は短いので展開して置く（鳴らした瞬間に遅れない）。実況はモノラル。
    /// </summary>
    public class AudioImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/Music/";
        public const string CrowdFolder = "Assets/Resources/Crowd/";
        public const string VoiceFolder = "Assets/Resources/Voice/";

        // 設定を変えたら数を上げる（上げると、音声が取り込み直される）
        public override uint GetVersion()
        {
            return 2;
        }

        void OnPreprocessAudio()
        {
            bool music = assetPath.StartsWith(Folder), voice = assetPath.StartsWith(VoiceFolder);
            if (!music && !voice && !assetPath.StartsWith(CrowdFolder)) return;

            AudioImporter importer = (AudioImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool longClip = music && (name == "play" || name == "title" || name == "crowd");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = longClip ? 0.45f : 0.6f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = voice;
            importer.loadInBackground = false;
        }
    }
}
