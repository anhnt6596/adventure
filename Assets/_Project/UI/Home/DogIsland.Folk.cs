using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The islanders: from far off they are too small to see, so they are neither drawn nor moved.
public sealed partial class DogIsland
{
    const int Couriers = 2, FolkClips = Couriers + 1;   // the bake's first clips: each courier's, then all the others'

    // One mesh holds people and what stands still about them (a stall, a boat); the still part lies first in it.
    readonly List<(SkinnedMeshRenderer skin, int still, int all)> _folk = new();
    bool _folkAway;

    // Sorts the triangles, those of no joint first, and says how many indices they are.
    static int StillFirst(int[] indices, BoneWeight[] weights)
    {
        var moving = new List<int>(indices.Length);
        int still = 0;
        foreach (int corner in indices)   // all three of a triangle hang on one joint
            if (weights[corner].boneIndex0 > 0) moving.Add(corner);
            else indices[still++] = corner;
        moving.CopyTo(indices, still);
        return still;
    }

    void ShowFolk(bool there)
    {
        if (there != _folkAway) return;
        _folkAway = !there;
        foreach (var (skin, still, all) in _folk)
        {
            skin.enabled = there || still > 0;
            if (still > 0) skin.sharedMesh.SetSubMesh(0, new SubMeshDescriptor(0, there ? all : still));
        }
        // A courier's load and feet are meshes of their own.
        for (int i = 0; i < Couriers; i++) _clips[i].First.gameObject.SetActive(there);
        if (_haggler) _haggler.gameObject.SetActive(there && _hagglerIn);
        if (!there) return;
        for (int i = 0; i < FolkClips; i++)
        {
            _clips[i].Forget();
            _clips[i].Play(_time);
        }
    }
}
