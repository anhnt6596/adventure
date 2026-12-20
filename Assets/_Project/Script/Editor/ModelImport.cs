using UnityEditor;
using UnityEngine;

// The Blender figures under Resources/Models (Docs/art/MODELS.md) all import the same way: geometry, vertex colours, the
// named transforms, and each material slot on the Look material it is named for (Figure, FigureNoShadows,
// ClothNoShadows...), so a model comes out of import with its final materials, shadow taking included.
public class ModelImport : AssetPostprocessor
{
    const string Folder = "Assets/_Project/Resources/Models/";
    const string Look = "Assets/_Project/Rendering/Materials/Resources/Look/";

    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var importer = (ModelImporter)assetImporter;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importAnimation = false;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.preserveHierarchy = true;
        importer.isReadable = false;
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.meshCompression = ModelImporterMeshCompression.Off;
    }

    Material OnAssignMaterialModel(Material material, Renderer renderer)
    {
        if (!assetPath.StartsWith(Folder)) return null;
        string path = Look + material.name + ".mat";
        context.DependsOnSourceAsset(path);
        var look = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (look == null) Debug.LogError($"[ModelImport] {assetPath}: no Look material '{material.name}' for {renderer.name}.");
        return look;
    }
}
