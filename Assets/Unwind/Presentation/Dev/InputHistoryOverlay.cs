using Unwind.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unwind.Presentation
{
    /// <summary>
    /// Development overlay listing the recent inputs of both fighters, consecutive identical ticks
    /// merged into one row with a tick count. Needs a <see cref="UIDocument"/> whose tree has the
    /// columns <c>Player0InputHistory</c> and <c>Player1InputHistory</c>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class InputHistoryOverlay : MonoBehaviour
    {
        [Tooltip("Template cloned for each row.")]
        [SerializeField] private VisualTreeAsset rowTemplate;

        [Tooltip("Direction and button sprites.")]
        [SerializeField] private InputIcons iconAtlasSo;

        [Tooltip("Rows kept per fighter.")]
        [SerializeField] private int maxHistoryEntries = 15;

        [Tooltip("Largest tick count shown on a row; a longer hold starts a new row.")]
        [SerializeField] private int maxFrameCount = 999;

        static readonly string[] ColumnNames = { "Player0InputHistory", "Player1InputHistory" };

        readonly InputHistoryColumn[] _columns = new InputHistoryColumn[2];
        string[] _tickTexts;
        VisualElement _root;

        void Start()
        {
            Build();
            Hide();
        }

        /// <summary>Shows the overlay with empty history; a column shows only for a fighter that has a controller.</summary>
        public void Show(bool playerOneControlled, bool playerTwoControlled)
        {
            Build();
            _root.style.display = DisplayStyle.Flex;
            for (var slot = 0; slot < _columns.Length; slot++)
            {
                _columns[slot].Clear();
                _columns[slot].SetVisible(slot == 0 ? playerOneControlled : playerTwoControlled);
            }
        }

        /// <summary>Hides the overlay.</summary>
        public void Hide()
        {
            if (_root != null) _root.style.display = DisplayStyle.None;
        }

        /// <summary>Adds the newest input sample of fighter <paramref name="slot"/>.</summary>
        public void Record(int slot, in InputSample sample) => _columns[slot]?.Record(sample);

        /// <summary>Creates the rows, again whenever the document has rebuilt its tree.</summary>
        void Build()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null || root == _root) return;
            _root = root;
            _tickTexts = new string[maxFrameCount + 1];
            for (var slot = 0; slot < _columns.Length; slot++)
                _columns[slot] = new InputHistoryColumn(root.Q<VisualElement>(ColumnNames[slot]), rowTemplate, iconAtlasSo,
                    maxHistoryEntries, maxFrameCount, TickText);
        }

        string TickText(int ticks) => _tickTexts[ticks] ??= ticks.ToString();
    }
}
