using Unwind.Sim;
using UnityEngine.UIElements;

namespace Unwind.Presentation
{
    /// <summary>One row of the input history: tick count, then the direction icon and the icons of the held buttons.</summary>
    public sealed class InputHistoryRow
    {
        const string IconClass = "input-icon";

        readonly Label _ticks;
        readonly Image _direction;
        readonly Image[] _buttons = new Image[InputIcons.ButtonCount];

        /// <summary>The element of the row in the visual tree.</summary>
        public VisualElement Root { get; }

        /// <summary>
        /// Clones <paramref name="template"/>, which holds a label named <c>FrameCount</c> and a container
        /// named <c>ButtonContainer</c>, and fills the container with one icon per direction and button.
        /// The row starts hidden.
        /// </summary>
        public InputHistoryRow(VisualTreeAsset template, InputIcons icons)
        {
            Root = new VisualElement();
            template.CloneTree(Root);
            _ticks = Root.Q<Label>("FrameCount");
            var container = Root.Q<VisualElement>("ButtonContainer");

            _direction = AddIcon(container);
            for (var bit = 0; bit < _buttons.Length; bit++)
            {
                _buttons[bit] = AddIcon(container);
                _buttons[bit].sprite = icons.OfButton(bit);
            }
            Hide();
        }

        /// <summary>Shows <paramref name="run"/>, with <paramref name="ticks"/> as its tick count text.</summary>
        public void Show(in InputRun run, InputIcons icons, string ticks)
        {
            Root.style.display = DisplayStyle.Flex;
            _ticks.text = ticks;

            var sprite = icons.Of(run.Direction);
            _direction.sprite = sprite;
            SetVisible(_direction, sprite);
            for (var bit = 0; bit < _buttons.Length; bit++)
                SetVisible(_buttons[bit], (run.Held & (Buttons)(1 << bit)) != 0);
        }

        /// <summary>Replaces the tick count text.</summary>
        public void ShowTicks(string ticks) => _ticks.text = ticks;

        /// <summary>Hides the row.</summary>
        public void Hide() => Root.style.display = DisplayStyle.None;

        static Image AddIcon(VisualElement container)
        {
            var icon = new Image();
            icon.AddToClassList(IconClass);
            container.Add(icon);
            return icon;
        }

        static void SetVisible(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
