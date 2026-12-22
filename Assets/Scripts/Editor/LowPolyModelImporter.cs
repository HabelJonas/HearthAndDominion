using UnityEditor;
using UnityEngine;

namespace HearthAndDominion.Editor
{
    /// <summary>
    /// Import rules for every model under Assets/Art/Models: no rig, no animation, and the
    /// HD_* material slots from Blender point to the shared materials in Assets/Art/Materials.
    /// </summary>
    public sealed class LowPolyModelImporter : AssetPostprocessor
    {
        const string ModelRoot = "Assets/Art/Models/";
        const string MaterialRoot = "Assets/Art/Materials/";

        bool Applies => assetPath.StartsWith(ModelRoot);

        void OnPreprocessModel()
        {
            if (!Applies) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
        }

        Material OnAssignMaterialModel(Material source, Renderer renderer)
        {
            if (!Applies) return null;
            var path = MaterialRoot + source.name + ".mat";
            context.DependsOnArtifact(path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
    }
}
