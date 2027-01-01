// Where a model's files lie, by the kind its name begins with: Resources/Models/<folder>/<name>. The skin, the motion and
// the parts of a model begin with its name, so they lie beside it. A folder says what a thing is, never what uses it: a
// hound is a hound whether a skill calls it or a card. The export scripts read this table too
// (Tools/Blender/model_paths.py and .js): keep each line as { "prefix", "folder" }.
public static class ModelKey
{
    static readonly string[,] Folders =
    {
        { "Admiral", "Admirals" },
        { "Dragon", "Dragons" },
        { "Hound", "Hounds" },
        { "CatFort", "CatForts" },
        { "CatIsland", "Islands" },
        { "DogIsland", "Islands" },
        { "DogShip", "Ships" },
        { "Rock", "Nature" },
        { "Tree", "Nature" },
        { "Village", "Village" },
        { "", "Figures" },
    };

    public static string Of(string name)
    {
        for (int i = 0; ; i++)
            if (name.StartsWith(Folders[i, 0], System.StringComparison.Ordinal)) return $"Models/{Folders[i, 1]}/{name}";
    }
}
