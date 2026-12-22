using Core.Save;

// What the player chose about how the game behaves on this device, in one save file of its own. A new setting is a
// property here with its default. Progress (what was seen, won or owned) belongs to CardCollection, not here.
public sealed class SettingsService : ISavable
{
    public string SaveKey => "settings";

    readonly SaveService _save;
    bool _followSkills = true, _collectionRows, _languageChosen;

    public SettingsService(SaveService save)
    {
        _save = save;
        _save.Register(this);
    }

    // The camera goes with every cast of an admiral's skill; off, only with the first one ever of each skill.
    public bool FollowSkills { get => _followSkills; set => Set(ref _followSkills, value); }

    // The collection shown as rows instead of a grid.
    public bool CollectionRows { get => _collectionRows; set => Set(ref _collectionRows, value); }

    // The player picked a language; which one is kept by the Localization package.
    public bool LanguageChosen { get => _languageChosen; set => Set(ref _languageChosen, value); }

    void Set(ref bool field, bool value)
    {
        if (field == value) return;
        field = value;
        _save.Save(SaveKey);
    }

    public void Save(SaveBag bag)
    {
        bag.Set("followSkills", _followSkills);
        bag.Set("collectionRows", _collectionRows);
        bag.Set("languageChosen", _languageChosen);
    }

    public void Load(SaveBag bag)
    {
        _followSkills = bag.Get("followSkills", true);
        _collectionRows = bag.Get("collectionRows", false);
        _languageChosen = bag.Get("languageChosen", false);
    }
}
