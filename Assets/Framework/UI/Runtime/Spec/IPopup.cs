namespace Core.UI
{
    public interface IPopup : IUIView
    {
        bool CloseOnEscape { get; }
        void Close();
    }

    // A popup that fills the screen and lets nothing through: what lies under it need not be loaded or drawn (IUISystem.ScreenCovered).
    public interface ICoversScreen : IPopup { }
}
