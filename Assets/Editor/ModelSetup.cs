using UnityEngine;
using UnityEditor;

// Keep the source clip as a legacy, looping clip; no proprietary animation package needed.
public sealed class ModelSetup : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.isReadable = true;
        if (!assetPath.EndsWith("CesiumMan.fbx")) return;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips) { clip.loopTime = true; clip.wrapMode = WrapMode.Loop; }
        importer.clipAnimations = clips;
    }
}
