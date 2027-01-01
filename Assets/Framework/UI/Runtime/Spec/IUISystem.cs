using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Core.UI
{
    public enum UILayer
    {
        HUD = 0,
        Sheet = 1,
        Popup = 2,
        Overlay = 3,
        Toast = 4,
        Blocking = 5,
        Debug = 6,
    }

    public interface IUISystem
    {
        event Action<Vector2> OnScreenTapped;
        T Show<T>() where T : IUIView;
        void Hide<T>() where T: IUIView;
        void Hide(IUIView ui);
        T Get<T>() where T : IUIView;
        void SetUILayer(IUIView ui, UILayer layer);
        List<T> GetActiveUIs<T>() where T : IUIView;
        VisualElement GetLayer(UILayer layer);
        UILayer GetUILayer(IUIView ui);
        T CreateUIElement<T>() where T : IUIElement;
        IPopup GetTopPopup();
        // The topmost of one kind, whatever else lies over it; null for none.
        T GetTopPopup<T>() where T : class;
        (IPopup popup, UILayer layer) GetTopPopupWithLayer();
        bool IsPointerOverUI();

        // A popup built in code, with no UXML registered: it stands in the view it belongs to, under that view's styles,
        // and is over once it is taken out of the hierarchy.
        void ShowIn(VisualElement host, VisualElement popup);
        // Whether any popup is up, of either kind; and that it may have changed.
        bool AnyPopup { get; }
        // Nothing under the popups can be seen: a 3D scene there is not loaded until it can, and not drawn.
        bool ScreenCovered { get; }
        event Action PopupsChanged;
        IReadOnlyList<VisualElement> Built { get; }   // those built in code (ShowIn) that are open, the first opened first
        VisualElement TopBuilt { get; }   // the last opened of those built in code (ShowIn), null with none
    }
}
