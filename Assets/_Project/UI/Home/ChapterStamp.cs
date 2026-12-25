using UnityEngine.UIElements;

// A chapter's stamp on the map: its picture on a disc of its colour, stitched round (StageMap.uss). One size everywhere; the pictures all stand in
// the same frame, so one place shows every one right. shut: the next chapter, a faded "?" with a lock.
public sealed class ChapterStamp : VisualElement
{
    public ChapterStamp(ChapterDef chapter, bool shut = false)
    {
        AddToClassList("stamp");
        EnableInClassList("stamp--shut", shut);
        Part(this, "stamp__foot");
        var disc = Part(this, "stamp__disc");
        if (!shut && chapter != null) disc.style.backgroundColor = chapter.color;
        Part(disc, "stamp__stitch");
        if (shut)
        {
            var mark = new Label("?") { pickingMode = PickingMode.Ignore };
            mark.AddToClassList("stamp__mark");
            disc.Add(mark);
            Part(this, "stamp__lock").AddToClassList("icon--lock");
        }
        else if (chapter != null) Part(disc, "stamp__picture").AddToClassList("chapter--" + chapter.id);
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }
}
