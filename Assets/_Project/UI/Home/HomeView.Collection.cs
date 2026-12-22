using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public partial class HomeView
{
    SettingsService _settings;
    bool _collectionRows;

    [VContainer.Inject]
    public void Construct(SettingsService settings) => _settings = settings;

    Button _gridMode, _rowMode, _orderButton;
    Label _sortCaption, _viewCaption;

    void PrepareCollection()
    {
        if (_gridMode == null)
        {
            var page = _pages[Page.Cards].page;
            page.styleSheets.Add(Kit.Style("CardViews"));
            _collectionRows = _settings.CollectionRows;
            _orderButton = page.Q<Button>("sort-button");
            var tools = _orderButton.parent;
            tools.Insert(0, _sortCaption = new Label());
            // The mockup has one ordering, shared with previous/next in details.
            _orderButton.SetEnabled(false);
            tools.Add(_viewCaption = new Label());
            var modes = new VisualElement();
            modes.AddToClassList("collection-modes");
            tools.Add(modes);
            modes.Add(_gridMode = LayoutButton(false));
            modes.Add(_rowMode = LayoutButton(true));
        }
        _sortCaption.text = L.Text("cards.sort");
        _orderButton.text = L.Text("cards.defaultOrder");
        _viewCaption.text = L.Text("cards.view");
        _gridMode.tooltip = L.Text("cards.grid");
        _rowMode.tooltip = L.Text("cards.list");
        Kit.SetRole(_gridMode, _collectionRows ? Kit.Role.Blue : Kit.Role.Green);
        Kit.SetRole(_rowMode, _collectionRows ? Kit.Role.Green : Kit.Role.Blue);
    }

    Button LayoutButton(bool rows)
    {
        var button = Kit.Button("", Kit.Role.Blue, Kit.Size.Icon, () => SwitchLayout(rows));
        for (int i = 0; i < 4; i++)
        {
            var block = new VisualElement { pickingMode = PickingMode.Ignore };
            block.AddToClassList("collection-mode-block");
            bool line = rows && i % 2 == 1;
            block.style.left = i % 2 == 0 ? 14 : rows ? 36 : 42;
            block.style.top = (i < 2 ? 14 : 42) + (line ? 5 : 0);
            block.style.width = line ? 30 : rows ? 16 : 22;
            block.style.height = line ? 12 : 22;
            button.Add(block);
        }
        return button;
    }

    void SwitchLayout(bool rows)
    {
        if (_collectionRows == rows) return;
        CloseMenu();
        float top = _cardsScroll.contentViewport.worldBound.yMin;
        var anchor = _cardsScroll.scrollOffset.y > 0
            ? VisibleCards().FirstOrDefault(c => CollectionFace(c.id) is VisualElement entry &&
                entry.worldBound.yMax > top + 24 && entry.worldBound.yMin < _cardsScroll.contentViewport.worldBound.yMax)
            : null;
        _collectionRows = rows;
        _settings.CollectionRows = rows;
        BuildCollection();
        if (anchor == null) return;
        var face = CollectionFace(anchor.id);
        void RestoreAnchor(GeometryChangedEvent evt)
        {
            face.UnregisterCallback<GeometryChangedEvent>(RestoreAnchor);
            if (face.panel == null) return;
            var offset = _cardsScroll.scrollOffset;
            offset.y += face.worldBound.yMin - top - (rows ? 40 : 24);
            _cardsScroll.scrollOffset = offset;
        }
        face.RegisterCallback<GeometryChangedEvent>(RestoreAnchor);
    }

    VisualElement CollectionRow(CardDef card, VisualElement face)
    {
        var cell = new VisualElement();
        cell.AddToClassList("collection-row");
        face.style.height = 172;
        cell.Add(face);
        var summary = new VisualElement { pickingMode = PickingMode.Ignore };
        summary.AddToClassList("collection-summary");
        cell.Add(summary);
        var title = new Label(CardFace.NameOf(card));
        title.AddToClassList("collection-name");
        summary.Add(title);
        bool owned = _cards.Owns(card.id);
        int have = _cards.Shards(card.id);
        int need = _cards.UnlockShards(card);
        string status = owned ? L.Text("cards.level") + " " + _cards.Level(card.id)
            : L.Text(have >= need ? "cards.enough" : "cards.locked");
        var stats = new VisualElement();
        stats.AddToClassList("collection-stats");
        stats.Add(new Label(status));
        int rank = owned ? _cards.Rank(card.id) : Mathf.Max(1, card.startStars);
        for (int i = 0; i < rank; i++)
        {
            var dot = new VisualElement();
            dot.AddToClassList("collection-dot");
            stats.Add(dot);
        }
        summary.Add(stats);
        if (!owned || card.kind != CardKind.Guard)
        {
            if (owned && !_cards.NextRankShards(card, out need)) need = 0;
            var progress = CardFace.ShardBar(have, need);
            progress.AddToClassList("collection-progress");
            var icon = new VisualElement();
            icon.AddToClassList("collection-shard");
            summary.Add(progress);
            summary.Add(icon);
        }
        return cell;
    }
}
